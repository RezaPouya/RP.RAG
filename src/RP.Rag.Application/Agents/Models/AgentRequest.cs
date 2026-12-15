namespace RP.Rag.Application.Agents.Models;

public sealed record AgentRequest
{
    public required IReadOnlyList<AgentMessage> Messages { get; init; }
    public IReadOnlyList<AgentToolDefinition> Tools { get; init; } = [];
    public string ToolChoice { get; init; } = "auto";
}
