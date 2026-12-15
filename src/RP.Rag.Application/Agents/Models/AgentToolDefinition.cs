namespace RP.Rag.Application.Agents.Models;

public sealed record AgentToolDefinition(
    string Name,
    string Description,
    string ParametersJson);
