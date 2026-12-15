namespace RP.Rag.Application.Agents.Models;

public sealed record AgentMessage
{
    public required string Role { get; init; }
    public string? Content { get; init; }
    public IReadOnlyList<AgentToolCall>? ToolCalls { get; init; }
    public string? ToolCallId { get; init; }
}
