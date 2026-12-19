using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RP.Rag.Application.Tracing;
using RP.Rag.Application.Tracing.Models;
using RP.Rag.Domain.Entities;
using RP.Rag.Infrastructure.Data;

namespace RP.Rag.Infrastructure.Tracing;

public sealed class AssistantTraceService(
    IDbContextFactory<RpRagDbContext> dbFactory,
    IOptionsMonitor<TracingOptions> options,
    ILogger<AssistantTraceService> logger) : IAssistantTraceService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly SemaphoreSlim FileLock = new(1, 1);
    private readonly IOptionsMonitor<TracingOptions> _optionsMonitor = options;
    private TracingOptions _options => _optionsMonitor.CurrentValue;

    public async Task<Guid> RecordAsync(AssistantTraceRecord record, CancellationToken cancellationToken = default)
    {
        var trace = new AssistantTrace
        {
            Id = Guid.NewGuid(),
            UserId = record.UserId,
            ConversationId = record.ConversationId,
            CreatedAt = DateTime.UtcNow,
            Question = record.Question,
            Answer = record.Answer,
            Model = record.Model,
            TookMs = record.TookMs,
            IsBlocked = record.IsBlocked,
            BlockReason = record.BlockReason,
            Succeeded = record.Succeeded,
            Error = record.Error,
            SystemPrompt = record.SystemPrompt,
            UserPrompt = record.UserPrompt,
            StepsJson = JsonSerializer.Serialize(record.Steps, JsonOptions),
            ToolCallsJson = JsonSerializer.Serialize(record.ToolCalls, JsonOptions),
            AgentTranscriptJson = record.AgentTranscriptJson,
            GuardrailJson = record.GuardrailJson,
            PromptTokens = record.PromptTokens,
            CompletionTokens = record.CompletionTokens,
            TotalTokens = record.TotalTokens
        };

        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
            db.AssistantTraces.Add(trace);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to persist assistant trace {TraceId} to the database.", trace.Id);
        }

        await WriteFileAsync(trace, cancellationToken);

        logger.LogInformation(
            "Assistant trace {TraceId}: conversation={ConversationId}, steps={StepCount}, toolCalls={ToolCalls}, blocked={Blocked}, succeeded={Succeeded}, tookMs={TookMs}",
            trace.Id, trace.ConversationId, record.Steps.Count, record.ToolCalls.Count, trace.IsBlocked, trace.Succeeded, trace.TookMs);

        return trace.Id;
    }

    public async Task<AssistantTraceDetails?> GetAsync(string userId, Guid traceId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var trace = await db.AssistantTraces.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == traceId && x.UserId == userId, cancellationToken);

        if (trace is null)
            return null;

        return new AssistantTraceDetails(
            trace.Id,
            trace.UserId,
            trace.ConversationId,
            trace.CreatedAt,
            trace.Question,
            trace.Answer,
            trace.Model,
            trace.TookMs,
            trace.IsBlocked,
            trace.BlockReason,
            trace.Succeeded,
            trace.Error,
            trace.SystemPrompt,
            trace.UserPrompt,
            ReadJson<TraceStep>(trace.StepsJson),
            ReadJson<TraceToolCall>(trace.ToolCallsJson),
            trace.AgentTranscriptJson,
            trace.GuardrailJson,
            trace.PromptTokens,
            trace.CompletionTokens,
            trace.TotalTokens);
    }

    public async Task<IReadOnlyList<AssistantTraceSummary>> GetRecentAsync(
        string userId,
        Guid? conversationId = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        take = Math.Clamp(take <= 0 ? _options.RecentTake : take, 1, 200);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var query = db.AssistantTraces.AsNoTracking().Where(x => x.UserId == userId);
        if (conversationId is not null)
            query = query.Where(x => x.ConversationId == conversationId);

        var rows = await query
            .OrderByDescending(x => x.CreatedAt)
            .Take(take)
            .Select(x => new
            {
                x.Id,
                x.ConversationId,
                x.CreatedAt,
                x.Question,
                x.Model,
                x.TookMs,
                x.IsBlocked,
                x.Succeeded,
                x.StepsJson,
                x.TotalTokens
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(x => new AssistantTraceSummary(
                x.Id,
                x.ConversationId,
                x.CreatedAt,
                x.Question,
                x.Model,
                x.TookMs,
                x.IsBlocked,
                x.Succeeded,
                ReadJson<TraceStep>(x.StepsJson).Count,
                x.TotalTokens))
            .ToList();
    }

    private async Task WriteFileAsync(AssistantTrace trace, CancellationToken cancellationToken)
    {
        if (!_options.FileEnabled)
            return;

        try
        {
            var directory = Path.GetFullPath(string.IsNullOrWhiteSpace(_options.Directory) ? "logs/traces" : _options.Directory);
            Directory.CreateDirectory(directory);

            var file = Path.Combine(directory, $"{trace.CreatedAt:yyyy-MM-dd}.jsonl");
            var line = JsonSerializer.Serialize(new
            {
                trace.Id,
                trace.UserId,
                trace.ConversationId,
                trace.CreatedAt,
                trace.Question,
                trace.Answer,
                trace.Model,
                trace.TookMs,
                trace.IsBlocked,
                trace.BlockReason,
                trace.Succeeded,
                trace.Error,
                trace.SystemPrompt,
                trace.UserPrompt,
                Steps = ReadJson<TraceStep>(trace.StepsJson),
                ToolCalls = ReadJson<TraceToolCall>(trace.ToolCallsJson),
                trace.AgentTranscriptJson,
                trace.GuardrailJson,
                trace.PromptTokens,
                trace.CompletionTokens,
                trace.TotalTokens
            }, JsonOptions);

            await FileLock.WaitAsync(cancellationToken);
            try
            {
                await File.AppendAllTextAsync(file, line + Environment.NewLine, cancellationToken);
            }
            finally
            {
                FileLock.Release();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to append assistant trace {TraceId} to the trace file.", trace.Id);
        }
    }

    private static IReadOnlyList<T> ReadJson<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            return JsonSerializer.Deserialize<List<T>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
