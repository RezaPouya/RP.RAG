using RP.Rag.Application.Conversations.Models;

namespace RP.Rag.Application.Conversations;

public interface IUserMemoryService
{
    Task<UserMemorySnapshot> GetAsync(string userId, CancellationToken cancellationToken = default);
    Task<UserMemorySnapshot> RefreshAsync(string userId, CancellationToken cancellationToken = default);
    Task ClearAsync(string userId, CancellationToken cancellationToken = default);
    Task<bool> RemoveFactAsync(string userId, string key, CancellationToken cancellationToken = default);
    Task<UserMemorySnapshot> UpdateCustomAsync(
        string userId,
        string? customSummary,
        string? customInstructions,
        CancellationToken cancellationToken = default);
}
