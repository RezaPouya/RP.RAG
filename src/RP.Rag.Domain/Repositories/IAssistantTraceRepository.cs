using RP.Rag.Domain.Entities;

namespace RP.Rag.Domain.Repositories;

/// <summary>Read and write access to assistant request traces.</summary>
public interface IAssistantTraceRepository
{
    void Add(AssistantTrace trace);

    Task<AssistantTrace?> GetAsync(string userId, Guid traceId, CancellationToken ct = default);

    Task<IReadOnlyList<AssistantTraceListItem>> GetRecentAsync(
        string userId, Guid? conversationId, int take, CancellationToken ct = default);
}

/// <summary>A lightweight trace row for recent-trace listings.</summary>
public sealed record AssistantTraceListItem(
    Guid Id,
    Guid? ConversationId,
    DateTime CreatedAt,
    string Question,
    string? Model,
    long TookMs,
    bool IsBlocked,
    bool Succeeded,
    string? StepsJson,
    int TotalTokens);
