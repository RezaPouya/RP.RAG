using System.Security.Claims;
using RP.Rag.Application.Agents.Models;

namespace RP.Rag.Application.Agents;

public interface IAgentOrchestrator
{
    Task<AgentExecutionResult> ExecuteAsync(
        ClaimsPrincipal principal,
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default);
}
