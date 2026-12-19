using RP.RAG.Application.Ask;

namespace RP.Rag.Application.Agents.Models;

public sealed record AgentToolExecutionRecord(
    string Name,
    string ArgumentsJson,
    bool Succeeded,
    long DurationMs,
    string ResultContent);

public sealed record AgentExecutionResult(
    string Answer,
    string ModelName,
    int ToolCallCount,
    IReadOnlyList<AgentMessage>? Transcript = null,
    IReadOnlyList<AgentToolExecutionRecord>? ToolExecutions = null,
    TokenUsage? Usage = null);
