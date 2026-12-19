using RP.Rag.Application.Agents.Models;

namespace RP.Rag.Application.Agents;

public interface IAgentOrchestrator
{
    Task<AgentExecutionResult> ExecuteAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default);
}
