using Microsoft.EntityFrameworkCore;
using RP.Rag.Domain.Entities;
using RP.Rag.Domain.Repositories;

namespace RP.Rag.Infrastructure.Data.Repositories;

public sealed class UserMemoryRepository(RpRagDbContext db) : IUserMemoryRepository
{
    public Task<UserMemory?> GetAsync(string userId, CancellationToken ct = default) =>
        db.UserMemories.SingleOrDefaultAsync(x => x.UserId == userId, ct);

    public void Add(UserMemory memory) => db.UserMemories.Add(memory);

    public async Task ClearAsync(string userId, CancellationToken ct = default) =>
        await db.UserMemories.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
}
