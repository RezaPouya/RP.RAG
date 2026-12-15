using System.Security.Claims;
using RP.Rag.Application.Agents.Models;

namespace RP.Rag.Application.Agents;

/// <summary>Executes only application-registered tools. User identity is trusted execution context, never model input.</summary>
public interface IAgentToolExecutor
{
    IReadOnlyList<AgentToolDefinition> GetDefinitions();

    Task<AgentToolResult> ExecuteAsync(
        ClaimsPrincipal principal,
        string toolName,
        string argumentsJson,
        CancellationToken cancellationToken = default);
}
