using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RP.Rag.Application.Agents;
using RP.Rag.Application.Agents.Models;
using RP.RAG.Application.Ask;

namespace RP.Rag.Infrastructure.Agents;

public sealed class AgentOrchestrator(
    IAgentModel model,
    IAgentToolExecutor toolExecutor,
    IOptionsMonitor<AgentOptions> options,
    ILogger<AgentOrchestrator> logger) : IAgentOrchestrator
{
    public async Task<AgentExecutionResult> ExecuteAsync(
        ClaimsPrincipal principal,
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(principal);
        if (principal.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value))
            throw new UnauthorizedAccessException("An authenticated user is required for Agent execution.");

        var settings = options.CurrentValue;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.MaxExecutionSeconds));
        var ct = timeout.Token;

        var definitions = toolExecutor.GetDefinitions();
        var messages = new List<AgentMessage>
        {
            new() { Role = "system", Content = systemPrompt },
            new() { Role = "user", Content = userPrompt }
        };

        var seenCallIds = new HashSet<string>(StringComparer.Ordinal);
        var executedToolSignatures = new HashSet<string>(StringComparer.Ordinal);
        var executedCalls = 0;
        var toolExecutions = new List<AgentToolExecutionRecord>();
        var totalUsage = TokenUsage.Empty;

        for (var round = 0; round <= settings.MaxRounds; round++)
        {
            ct.ThrowIfCancellationRequested();
            var response = await model.GenerateAsync(new AgentRequest
            {
                Messages = messages,
                Tools = definitions,
                ToolChoice = "auto"
            }, ct);

            if (response.Usage is not null)
                totalUsage = TokenUsage.Add(totalUsage, response.Usage);

            if (!response.HasToolCalls)
            {
                var answer = response.Content?.Trim();
                if (string.IsNullOrWhiteSpace(answer))
                    throw new InvalidOperationException("The Agent model returned an empty final answer.");
                messages.Add(new AgentMessage { Role = "assistant", Content = answer });

                var usage = totalUsage.TotalTokens > 0
                    ? totalUsage
                    : TokenUsage.Estimate(systemPrompt + "\n" + userPrompt, answer);

                return new AgentExecutionResult(answer, model.ModelName, executedCalls, messages.ToList(), toolExecutions, usage);
            }

            // MaxRounds limits tool-execution rounds. One additional model request is reserved
            // for a final natural-language response after the last tool result.
            if (round == settings.MaxRounds)
                throw new InvalidOperationException("Agent reached the maximum number of tool rounds without producing a final answer.");

            if (executedCalls + response.ToolCalls.Count > settings.MaxToolCalls)
                throw new InvalidOperationException("Agent exceeded the maximum number of tool calls.");

            var responseCallIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var call in response.ToolCalls)
            {
                if (string.IsNullOrWhiteSpace(call.Id) || !responseCallIds.Add(call.Id) || seenCallIds.Contains(call.Id))
                    throw new InvalidOperationException("Agent returned a missing or duplicate tool call id.");
            }

            messages.Add(new AgentMessage
            {
                Role = "assistant",
                Content = response.Content,
                ToolCalls = response.ToolCalls
            });

            foreach (var call in response.ToolCalls)
            {
                ct.ThrowIfCancellationRequested();
                executedCalls++;
                seenCallIds.Add(call.Id);

                var signature = call.Name + ":" + string.Concat(call.ArgumentsJson.Where(c => !char.IsWhiteSpace(c)));
                AgentToolResult result;
                var toolTimer = Stopwatch.StartNew();
                if (!executedToolSignatures.Add(signature))
                {
                    result = AgentToolResult.Failure("This exact operation was already executed during the current request and was not repeated.");
                }
                else
                {
                    try
                    {
                        result = await toolExecutor.ExecuteAsync(principal, call.Name, call.ArgumentsJson, ct);
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (ArgumentException ex)
                    {
                        logger.LogWarning(ex, "Agent tool argument validation failed for {ToolName}", call.Name);
                        result = AgentToolResult.Failure("Invalid tool arguments. Check the required fields and try again.");
                    }
                    catch (JsonException ex)
                    {
                        logger.LogWarning(ex, "Agent tool arguments were not valid JSON for {ToolName}", call.Name);
                        result = AgentToolResult.Failure("Tool arguments must be a valid JSON object.");
                    }
                    catch (UnauthorizedAccessException)
                    {
                        result = AgentToolResult.Failure("The current user is not authorized to perform this operation.");
                    }
                    catch (KeyNotFoundException)
                    {
                        result = AgentToolResult.Failure("The requested product or cart item was not found or is unavailable.");
                    }
                    catch (InvalidOperationException ex)
                    {
                        logger.LogInformation(ex, "Agent tool business rule rejected {ToolName}", call.Name);
                        result = AgentToolResult.Failure(ex.Message);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Agent tool execution failed for {ToolName}", call.Name);
                        result = AgentToolResult.Failure("The operation could not be completed due to an internal error.");
                    }
                }

                toolTimer.Stop();
                logger.LogInformation(
                    "Agent tool {ToolName} completed. Success={Succeeded}, DurationMs={DurationMs}",
                    call.Name, result.Succeeded, toolTimer.ElapsedMilliseconds);

                toolExecutions.Add(new AgentToolExecutionRecord(
                    call.Name,
                    call.ArgumentsJson,
                    result.Succeeded,
                    toolTimer.ElapsedMilliseconds,
                    result.Content));

                string toolContent;
                if (result.Succeeded)
                {
                    using var resultDocument = JsonDocument.Parse(result.Content);
                    toolContent = JsonSerializer.Serialize(new
                    {
                        success = true,
                        data = resultDocument.RootElement
                    });
                }
                else
                {
                    toolContent = JsonSerializer.Serialize(new
                    {
                        success = false,
                        error = result.Content
                    });
                }

                if (toolContent.Length > settings.MaxToolResultCharacters)
                    toolContent = JsonSerializer.Serialize(new { success = false, error = "Tool result exceeded the allowed size." });

                messages.Add(new AgentMessage
                {
                    Role = "tool",
                    ToolCallId = call.Id,
                    Content = toolContent
                });
            }
        }

        throw new InvalidOperationException("Agent did not produce a final answer.");
    }
}
