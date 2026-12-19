using RP.RAG.Application.Ask;

namespace RP.Rag.Application.Agents.Models;

public sealed record AgentResponse
{
    public string? Content { get; init; }
    public IReadOnlyList<AgentToolCall> ToolCalls { get; init; } = [];
    public string? FinishReason { get; init; }
    public TokenUsage? Usage { get; init; }
    public bool HasToolCalls => ToolCalls.Count > 0;
}
