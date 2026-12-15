using RP.Rag.Application.Agents.Models;

namespace RP.Rag.Application.Agents;

/// <summary>Provider-neutral interface for a chat model that can return function/tool calls.</summary>
public interface IAgentModel
{
    string ModelName { get; }

    Task<AgentResponse> GenerateAsync(
        AgentRequest request,
        CancellationToken cancellationToken = default);
}
