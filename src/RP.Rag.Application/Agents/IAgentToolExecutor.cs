using RP.Rag.Application.Agents.Models;

namespace RP.Rag.Application.Agents;

/// <summary>
/// Executes only application-registered tools. User identity comes from <c>ICurrentUser</c>
/// (server-side context), never from model input.
/// </summary>
public interface IAgentToolExecutor
{
    IReadOnlyList<AgentToolDefinition> GetDefinitions();

    Task<AgentToolResult> ExecuteAsync(
        string toolName,
        string argumentsJson,
        CancellationToken cancellationToken = default);
}
