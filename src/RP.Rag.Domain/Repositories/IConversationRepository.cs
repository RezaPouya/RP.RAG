using RP.Rag.Domain.Entities;

namespace RP.Rag.Domain.Repositories;

/// <summary>Read and write access to conversations and their messages.</summary>
public interface IConversationRepository
{
    Task<Conversation> CreateAsync(string userId, CancellationToken ct = default);

    Task<Conversation?> GetOwnedAsync(string userId, Guid conversationId, CancellationToken ct = default);

    Task<Conversation?> GetByIdAsync(Guid conversationId, CancellationToken ct = default);

    Task<IReadOnlyList<Conversation>> GetByUserAsync(string userId, int take, CancellationToken ct = default);

    Task<IReadOnlyList<ConversationMessage>> GetMessagesAsync(Guid conversationId, int take, CancellationToken ct = default);

    Task<IReadOnlyList<ConversationMessage>> GetRecentMessagesAsync(
        Guid conversationId, int afterSequence, int take, CancellationToken ct = default);

    Task<IReadOnlyList<ConversationMessage>> GetMessagesBetweenAsync(
        Guid conversationId, int afterSequence, int throughSequence, CancellationToken ct = default);

    Task<int> CountMessagesAsync(Guid conversationId, CancellationToken ct = default);

    Task<IReadOnlyList<Conversation>> GetPendingDistillationAsync(int minPendingMessages, CancellationToken ct = default);

    Task<int> AddMessageAsync(
        Guid conversationId, string role, string content, IReadOnlyList<int>? productIds, CancellationToken ct = default);

    Task<bool> DeleteAsync(string userId, Guid conversationId, CancellationToken ct = default);

    Task<bool> DeleteMessageAsync(string userId, Guid conversationId, int sequence, CancellationToken ct = default);

    Task ClearMemoryAsync(string userId, Guid conversationId, CancellationToken ct = default);

    Task AddTokenUsageAsync(
        Guid conversationId, int promptTokens, int completionTokens, int totalTokens, CancellationToken ct = default);

    Task<bool> UpdateDistilledMemoryAsync(
        Guid conversationId,
        int expectedThroughSequence,
        string? summary,
        string semanticMemoryJson,
        string episodicMemoryJson,
        int throughSequence,
        CancellationToken ct = default);
}
