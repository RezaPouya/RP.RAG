namespace RP.Rag.Application.Agents.Models;

public sealed record AgentToolCall(
    string Id,
    string Name,
    string ArgumentsJson);
