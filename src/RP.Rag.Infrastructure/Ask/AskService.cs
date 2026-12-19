using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RP.Rag.Application.Agents;
using RP.Rag.Application.Ask.Models;
using RP.Rag.Application.Conversations;
using RP.Rag.Application.Conversations.Models;
using RP.Rag.Application.Guardrails;
using RP.Rag.Application.Tracing;
using RP.Rag.Application.Tracing.Models;
using RP.Rag.Infrastructure.Agents;
using RP.Rag.Infrastructure.Ask;
using RP.RAG.Application.Ask;
using RP.RAG.Application.Catalog;
using RP.RAG.Application.Search;

namespace RP.RAG.Infrastructure.Ask;

public sealed class AskService(
    IHybridSearch hybrid,
    IProductCatalogService catalogService,
    IAnswerGeneratorResolver generatorResolver,
    IAgentOrchestrator agentOrchestrator,
    IOptions<AgentOptions> agentOptions,
    IPromptGuardrail promptGuardrail,
    IConversationMemoryService conversationMemory,
    IUserMemoryService userMemoryService,
    IAssistantTraceService traceService,
    PromptBuilder prompts,
    IOptions<AskOptions> options,
    ILogger<AskService> logger) : IAskService
{
    private static readonly Regex UrlPattern = new(@"(https?://|www\.)\S+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<AskResponse> AskAsync(
        ClaimsPrincipal user,
        string question,
        int? topProducts = null,
        Guid? conversationId = null,
        CancellationToken ct = default)
    {
        if (user.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("Authentication is required.");

        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("Authenticated user id is missing.");

        var opts = options.Value;
        var useAgent = agentOptions.Value.Enabled;
        var sw = Stopwatch.StartNew();

        var steps = new List<TraceStep>();
        var toolCalls = new List<TraceToolCall>();
        long lastMark = 0;

        void AddStep(string name, string? detail = null)
        {
            var now = sw.ElapsedMilliseconds;
            steps.Add(new TraceStep(name, DateTime.UtcNow, now - lastMark, detail));
            lastMark = now;
        }

        Guid activeConversationId = default;
        string? systemPrompt = null;
        string? userPrompt = null;
        string? agentTranscriptJson = null;
        string? modelName = null;

        try
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                throw new ArgumentException("Question cannot be empty.", nameof(question));
            }

            question = question.Trim();

            if (question.Length > opts.MaxQuestionLength)
            {
                question = question[..opts.MaxQuestionLength];
            }

            AddStep("request.received", $"questionLength={question.Length}, agentMode={useAgent}");

            // 1. Load conversation memory
            ConversationMemory memory;

            if (conversationId is null)
            {
                var created = await conversationMemory.CreateAsync(userId, ct);
                memory = new ConversationMemory(created.ConversationId, created.MessageCount, created.DistilledMemory, []);
            }
            else
            {
                var conversation = await conversationMemory.GetAsync(userId, conversationId.Value, ct)
                    ?? throw new KeyNotFoundException($"Conversation '{conversationId}' was not found.");

                memory = await conversationMemory.GetMemoryAsync(conversationId.Value, ct)
                    ?? throw new KeyNotFoundException($"Conversation '{conversationId}' was not found.");
            }

            activeConversationId = memory.ConversationId;

            AddStep("memory.loaded",
                $"conversationId={activeConversationId}, messageCount={memory.MessageCount}, recent={memory.RecentMessages.Count}, semantic={memory.SemanticFacts?.Count ?? 0}, episodic={memory.Episodes?.Count ?? 0}");

            // 2. Laya Guardrail Check
            var guardrailResult = await promptGuardrail.EvaluateAsync(question, ct);
            AddStep("guardrail.evaluated", $"allowed={guardrailResult.IsAllowed}, reason={guardrailResult.BlockReason}");

            if (!guardrailResult.IsAllowed)
            {
                logger.LogWarning("Question blocked by Laya guardrail: {Reason}", guardrailResult.BlockReason);

                await conversationMemory.AddMessageAsync(activeConversationId, ConversationMessageRole.User, question, productIds: null, cancellationToken: ct);
                var blockedCount = await conversationMemory.AddMessageAsync(activeConversationId, ConversationMessageRole.Assistant, "I cannot assist with that request.", productIds: null, cancellationToken: ct);
                AddStep("message.assistant.persisted", $"sequence={blockedCount}, blocked=true");

                sw.Stop();
                var blockedTraceId = await traceService.RecordAsync(new AssistantTraceRecord(
                    userId,
                    activeConversationId == default ? null : activeConversationId,
                    question,
                    "I cannot assist with that request.",
                    null,
                    sw.ElapsedMilliseconds,
                    IsBlocked: true,
                    BlockReason: guardrailResult.BlockReason,
                    Succeeded: true,
                    Error: null,
                    SystemPrompt: null,
                    UserPrompt: null,
                    Steps: steps,
                    ToolCalls: toolCalls,
                    AgentTranscriptJson: null), CancellationToken.None);

                return new AskResponse
                {
                    ConversationId = activeConversationId,
                    ConversationCount = blockedCount,
                    Question = question,
                    Answer = "I cannot assist with that request.",
                    IsBlocked = true,
                    BlockReason = guardrailResult.BlockReason,
                    TookMs = sw.ElapsedMilliseconds,
                    TraceId = blockedTraceId,
                    Products = [],
                    Sources = []
                };
            }

            // 3. Save User Message
            await conversationMemory.AddMessageAsync(activeConversationId, ConversationMessageRole.User, question, productIds: null, cancellationToken: ct);
            AddStep("message.user.persisted");

            // 4. Hybrid Retrieval
            var retrieval = await hybrid.RetrieveAsync(
                question,
                topProducts ?? opts.TopProducts,
                opts.ChunksPerProduct,
                onlyActive: true,
                ct);

            AddStep("retrieval.completed",
                $"products={retrieval.ProductIds.Count}, chunks={retrieval.Chunks.Count}, productIds=[{string.Join(",", retrieval.ProductIds)}]");

            var cards = await catalogService.GetCardsAsync(retrieval.ProductIds, onlyActive: true, ct);

            var products = retrieval.ProductIds
                .Where(cards.ContainsKey)
                .Select(id => cards[id])
                .ToList();

            AddStep("catalog.loaded", $"cards={products.Count}");

            // When Agent mode is disabled, preserve the original no-results fast path.
            // In Agent mode we still call the model with tools: a user may ask to inspect or update
            // their cart even when catalog retrieval finds no matching products.
            if (products.Count == 0 && !useAgent)
            {
                var noResultsCount = await conversationMemory.AddMessageAsync(
                    activeConversationId, ConversationMessageRole.Assistant, opts.NoResultsAnswer, productIds: null, cancellationToken: ct);
                AddStep("message.assistant.persisted", $"sequence={noResultsCount}, noResults=true");

                sw.Stop();
                var noResultsTraceId = await traceService.RecordAsync(new AssistantTraceRecord(
                    userId,
                    activeConversationId == default ? null : activeConversationId,
                    question,
                    opts.NoResultsAnswer,
                    null,
                    sw.ElapsedMilliseconds,
                    IsBlocked: false,
                    BlockReason: null,
                    Succeeded: true,
                    Error: null,
                    SystemPrompt: null,
                    UserPrompt: null,
                    Steps: steps,
                    ToolCalls: toolCalls,
                    AgentTranscriptJson: null), CancellationToken.None);

                return new AskResponse
                {
                    ConversationId = activeConversationId,
                    ConversationCount = noResultsCount,
                    Question = question,
                    Answer = opts.NoResultsAnswer,
                    TookMs = sw.ElapsedMilliseconds,
                    TraceId = noResultsTraceId,
                    Products = [],
                    Sources = []
                };
            }

            // 5. Filter Chunks & Build Prompt
            var productIds = products.Select(p => p.ProductId).ToList();
            var productIdsSet = productIds.ToHashSet();

            var chunks = retrieval.Chunks
                .Where(c => productIdsSet.Contains(c.ProductId))
                .ToList();

            var userMemory = await userMemoryService.GetAsync(userId, ct);
            AddStep("user_memory.loaded", $"facts={userMemory.Facts.Count}, episodes={userMemory.Episodes.Count}");

            userPrompt = prompts.BuildUserPrompt(question, products, chunks, memory, userMemory);
            systemPrompt = prompts.SystemPrompt;
            AddStep("prompt.built",
                $"systemChars={systemPrompt.Length}, userChars={userPrompt.Length}, products={products.Count}, chunks={chunks.Count}");

            // 6. Generate answer. Agent mode receives the trusted principal separately from model input.
            string raw;
            if (useAgent)
            {
                if (products.Count == 0)
                    userPrompt = "No matching catalog products were retrieved for this question. Do not invent product results. " + userPrompt;

                var execution = await agentOrchestrator.ExecuteAsync(user, prompts.SystemPrompt, userPrompt, ct);
                raw = execution.Answer;
                modelName = execution.ModelName;

                if (execution.ToolExecutions is { Count: > 0 })
                {
                    toolCalls.AddRange(execution.ToolExecutions.Select(t => new TraceToolCall(
                        t.Name,
                        t.ArgumentsJson,
                        t.Succeeded,
                        t.DurationMs,
                        Truncate(t.ResultContent, 2000))));
                }

                if (execution.Transcript is { Count: > 0 })
                {
                    agentTranscriptJson = JsonSerializer.Serialize(execution.Transcript, JsonOptions);
                }

                AddStep("llm.generation",
                    $"model={execution.ModelName}, toolCalls={execution.ToolCallCount}, transcriptMessages={execution.Transcript?.Count ?? 0}");

                logger.LogInformation("Agent completed with {ToolCalls} tool calls using model {Model}.",
                    execution.ToolCallCount, execution.ModelName);
            }
            else
            {
                IAnswerGenerator generator = generatorResolver.Resolve();
                raw = await generator.GenerateAsync(prompts.SystemPrompt, userPrompt, ct);
                modelName = generator.ModelName;
                AddStep("llm.generation", $"model={modelName}, toolCalls=0");
            }

            var answer = UrlPattern.Replace(raw, "").Trim();

            // 7. Save Assistant Message WITH Product IDs for history reconstruction
            var conversationCount = await conversationMemory.AddMessageAsync(
                activeConversationId, ConversationMessageRole.Assistant, answer, productIds: productIds.Count > 0 ? productIds : null, cancellationToken: ct);
            AddStep("message.assistant.persisted", $"sequence={conversationCount}");

            // 8. Keep cross-conversation user memory fresh (best-effort).
            try
            {
                await userMemoryService.RefreshAsync(userId, ct);
                AddStep("user_memory.refreshed");
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not refresh user memory for {UserId}", userId);
            }

            sw.Stop();

            var refByProduct = products
                .Select((p, i) => (p.ProductId, Ref: i + 1))
                .ToDictionary(x => x.ProductId, x => x.Ref);

            var traceId = await traceService.RecordAsync(new AssistantTraceRecord(
                userId,
                activeConversationId == default ? null : activeConversationId,
                question,
                answer,
                modelName,
                sw.ElapsedMilliseconds,
                IsBlocked: false,
                BlockReason: null,
                Succeeded: true,
                Error: null,
                SystemPrompt: systemPrompt,
                UserPrompt: userPrompt,
                Steps: steps,
                ToolCalls: toolCalls,
                AgentTranscriptJson: agentTranscriptJson), CancellationToken.None);

            logger.LogInformation(
                "Ask '{Question}': {Products} products, {Chunks} chunks, {Ms}ms, model={Model}, trace={TraceId}",
                question, products.Count, chunks.Count, sw.ElapsedMilliseconds, modelName, traceId);

            return new AskResponse
            {
                ConversationId = activeConversationId,
                ConversationCount = conversationCount,
                Question = question,
                Answer = answer,
                Model = modelName,
                TookMs = sw.ElapsedMilliseconds,
                TraceId = traceId,
                Products = products,
                Sources = chunks
                    .Select(c => new AskSource
                    {
                        ProductRef = refByProduct[c.ProductId],
                        ProductId = c.ProductId,
                        ChunkType = c.ChunkType,
                        Header = c.Header
                    })
                    .ToList()
            };
        }
        catch (Exception ex)
        {
            sw.Stop();

            try
            {
                await traceService.RecordAsync(new AssistantTraceRecord(
                    userId,
                    activeConversationId == default ? null : activeConversationId,
                    question.Trim(),
                    null,
                    modelName,
                    sw.ElapsedMilliseconds,
                    IsBlocked: false,
                    BlockReason: null,
                    Succeeded: false,
                    Error: ex.Message,
                    SystemPrompt: systemPrompt,
                    UserPrompt: userPrompt,
                    Steps: steps,
                    ToolCalls: toolCalls,
                    AgentTranscriptJson: agentTranscriptJson), CancellationToken.None);
            }
            catch (Exception traceEx)
            {
                logger.LogError(traceEx, "Failed to record an error trace for a failed ask request.");
            }

            throw;
        }
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
