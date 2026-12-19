namespace RP.Rag.Application.Tracing.Models;

/// <summary>A single timed step in the assistant pipeline.</summary>
public sealed record TraceStep(
    string Name,
    DateTime TimestampUtc,
    long DurationMs,
    string? Detail = null);

/// <summary>A tool invocation made by the agent during a request.</summary>
public sealed record TraceToolCall(
    string Name,
    string ArgumentsJson,
    bool Succeeded,
    long DurationMs,
    string? ResultPreview = null);

public sealed record AssistantTraceSummary(
    Guid Id,
    Guid? ConversationId,
    DateTime CreatedAt,
    string Question,
    string? Model,
    long TookMs,
    bool IsBlocked,
    bool Succeeded,
    int StepCount,
    int TotalTokens = 0);

public sealed record AssistantTraceDetails(
    Guid Id,
    string UserId,
    Guid? ConversationId,
    DateTime CreatedAt,
    string Question,
    string? Answer,
    string? Model,
    long TookMs,
    bool IsBlocked,
    string? BlockReason,
    bool Succeeded,
    string? Error,
    string? SystemPrompt,
    string? UserPrompt,
    IReadOnlyList<TraceStep> Steps,
    IReadOnlyList<TraceToolCall> ToolCalls,
    string? AgentTranscriptJson,
    string? GuardrailJson = null,
    int PromptTokens = 0,
    int CompletionTokens = 0,
    int TotalTokens = 0);

public sealed record AssistantTraceRecord(
    string UserId,
    Guid? ConversationId,
    string Question,
    string? Answer,
    string? Model,
    long TookMs,
    bool IsBlocked,
    string? BlockReason,
    bool Succeeded,
    string? Error,
    string? SystemPrompt,
    string? UserPrompt,
    IReadOnlyList<TraceStep> Steps,
    IReadOnlyList<TraceToolCall> ToolCalls,
    string? AgentTranscriptJson,
    string? GuardrailJson = null,
    int PromptTokens = 0,
    int CompletionTokens = 0,
    int TotalTokens = 0);
