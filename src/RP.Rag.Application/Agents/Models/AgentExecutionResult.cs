namespace RP.Rag.Application.Agents.Models;

public sealed record AgentExecutionResult(
    string Answer,
    string ModelName,
    int ToolCallCount);
