using RP.Rag.Domain.Entities;

namespace RP.Rag.Domain.Repositories;

/// <summary>Read and write access to the user-scoped cross-conversation memory.</summary>
public interface IUserMemoryRepository
{
    Task<UserMemory?> GetAsync(string userId, CancellationToken ct = default);

    void Add(UserMemory memory);

    Task ClearAsync(string userId, CancellationToken ct = default);
}
