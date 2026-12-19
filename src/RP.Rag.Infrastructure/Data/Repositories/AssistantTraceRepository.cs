using Microsoft.EntityFrameworkCore;
using RP.Rag.Domain.Entities;
using RP.Rag.Domain.Repositories;

namespace RP.Rag.Infrastructure.Data.Repositories;

public sealed class AssistantTraceRepository(RpRagDbContext db) : IAssistantTraceRepository
{
    public void Add(AssistantTrace trace) => db.AssistantTraces.Add(trace);

    public Task<AssistantTrace?> GetAsync(string userId, Guid traceId, CancellationToken ct = default) =>
        db.AssistantTraces.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == traceId && x.UserId == userId, ct);

    public async Task<IReadOnlyList<AssistantTraceListItem>> GetRecentAsync(
        string userId, Guid? conversationId, int take, CancellationToken ct = default)
    {
        var query = db.AssistantTraces.AsNoTracking().Where(x => x.UserId == userId);
        if (conversationId is not null)
            query = query.Where(x => x.ConversationId == conversationId);

        var rows = await query
            .OrderByDescending(x => x.CreatedAt)
            .Take(take)
            .Select(x => new
            {
                x.Id,
                x.ConversationId,
                x.CreatedAt,
                x.Question,
                x.Model,
                x.TookMs,
                x.IsBlocked,
                x.Succeeded,
                x.StepsJson,
                x.TotalTokens
            })
            .ToListAsync(ct);

        return rows
            .Select(x => new AssistantTraceListItem(
                x.Id,
                x.ConversationId,
                x.CreatedAt,
                x.Question,
                x.Model,
                x.TookMs,
                x.IsBlocked,
                x.Succeeded,
                x.StepsJson,
                x.TotalTokens))
            .ToList();
    }
}
