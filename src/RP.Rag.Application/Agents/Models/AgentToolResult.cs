namespace RP.Rag.Application.Agents.Models;

public sealed record AgentToolResult(bool Succeeded, string Content)
{
    public static AgentToolResult Success(string content) => new(true, content);
    public static AgentToolResult Failure(string safeMessage) => new(false, safeMessage);
}
