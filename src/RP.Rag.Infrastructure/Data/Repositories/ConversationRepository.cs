using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using RP.Rag.Domain.Entities;
using RP.Rag.Domain.Repositories;

namespace RP.Rag.Infrastructure.Data.Repositories;

public sealed class ConversationRepository(RpRagDbContext db) : IConversationRepository
{
    public async Task<Conversation> CreateAsync(string userId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Conversations.Add(conversation);
        await db.SaveChangesAsync(ct);
        return conversation;
    }

    public Task<Conversation?> GetOwnedAsync(string userId, Guid conversationId, CancellationToken ct = default) =>
        db.Conversations.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == conversationId && x.UserId == userId, ct);

    public Task<Conversation?> GetByIdAsync(Guid conversationId, CancellationToken ct = default) =>
        db.Conversations.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == conversationId, ct);

    public async Task<IReadOnlyList<Conversation>> GetByUserAsync(string userId, int take, CancellationToken ct = default) =>
        await db.Conversations.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.UpdatedAt)
            .Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ConversationMessage>> GetMessagesAsync(
        Guid conversationId, int take, CancellationToken ct = default) =>
        await db.ConversationMessages.AsNoTracking()
            .Where(x => x.ConversationId == conversationId)
            .OrderByDescending(x => x.Sequence)
            .Take(take)
            .OrderBy(x => x.Sequence)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ConversationMessage>> GetRecentMessagesAsync(
        Guid conversationId, int afterSequence, int take, CancellationToken ct = default) =>
        await db.ConversationMessages.AsNoTracking()
            .Where(x => x.ConversationId == conversationId && x.Sequence > afterSequence)
            .OrderByDescending(x => x.Sequence)
            .Take(take)
            .OrderBy(x => x.Sequence)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ConversationMessage>> GetMessagesBetweenAsync(
        Guid conversationId, int afterSequence, int throughSequence, CancellationToken ct = default) =>
        await db.ConversationMessages.AsNoTracking()
            .Where(x => x.ConversationId == conversationId &&
                        x.Sequence > afterSequence &&
                        x.Sequence <= throughSequence)
            .OrderBy(x => x.Sequence)
            .ToListAsync(ct);

    public Task<int> CountMessagesAsync(Guid conversationId, CancellationToken ct = default) =>
        db.ConversationMessages.AsNoTracking().CountAsync(x => x.ConversationId == conversationId, ct);

    public async Task<IReadOnlyList<Conversation>> GetPendingDistillationAsync(
        int minPendingMessages, CancellationToken ct = default) =>
        await db.Conversations.AsNoTracking()
            .Where(c => c.MessageCount - c.DistilledThroughSequence >= minPendingMessages)
            .ToListAsync(ct);

    public async Task<int> AddMessageAsync(
        Guid conversationId, string role, string content, IReadOnlyList<int>? productIds, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = "SELECT 1 FROM \"Conversations\" WHERE \"Id\" = @conversationId FOR UPDATE";

        var idParameter = command.CreateParameter();
        idParameter.ParameterName = "conversationId";
        idParameter.Value = conversationId;
        command.Parameters.Add(idParameter);

        var lockedConversation = await command.ExecuteScalarAsync(ct);
        var conversation = lockedConversation is null
            ? null
            : await db.Conversations.SingleOrDefaultAsync(x => x.Id == conversationId, ct);

        if (conversation is null)
            throw new KeyNotFoundException($"Conversation '{conversationId}' was not found.");

        var sequence = conversation.MessageCount + 1;

        db.ConversationMessages.Add(new ConversationMessage
        {
            ConversationId = conversationId,
            Sequence = sequence,
            Role = role,
            Content = content,
            CreatedAt = DateTime.UtcNow,
            ProductIdsJson = productIds is { Count: > 0 }
                ? JsonSerializer.Serialize(productIds)
                : null
        });

        conversation.MessageCount = sequence;
        conversation.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return sequence;
    }

    public async Task<bool> DeleteAsync(string userId, Guid conversationId, CancellationToken ct = default) =>
        await db.Conversations
            .Where(x => x.Id == conversationId && x.UserId == userId)
            .ExecuteDeleteAsync(ct) > 0;

    public async Task<bool> DeleteMessageAsync(
        string userId, Guid conversationId, int sequence, CancellationToken ct = default)
    {
        var conversation = await db.Conversations
            .SingleOrDefaultAsync(x => x.Id == conversationId && x.UserId == userId, ct);
        if (conversation is null)
            return false;

        var message = await db.ConversationMessages
            .SingleOrDefaultAsync(x => x.ConversationId == conversationId && x.Sequence == sequence, ct);
        if (message is null)
            return false;

        db.ConversationMessages.Remove(message);
        conversation.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task ClearMemoryAsync(string userId, Guid conversationId, CancellationToken ct = default) =>
        await db.Conversations
            .Where(x => x.Id == conversationId && x.UserId == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.DistilledMemory, (string?)null)
                .SetProperty(x => x.SemanticMemoryJson, (string?)null)
                .SetProperty(x => x.EpisodicMemoryJson, (string?)null)
                .SetProperty(x => x.DistilledThroughSequence, 0)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), ct);

    public async Task AddTokenUsageAsync(
        Guid conversationId, int promptTokens, int completionTokens, int totalTokens, CancellationToken ct = default)
    {
        if (promptTokens == 0 && completionTokens == 0 && totalTokens == 0)
            return;

        await db.Conversations
            .Where(x => x.Id == conversationId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.PromptTokens, x => x.PromptTokens + promptTokens)
                .SetProperty(x => x.CompletionTokens, x => x.CompletionTokens + completionTokens)
                .SetProperty(x => x.TotalTokens, x => x.TotalTokens + totalTokens), ct);
    }

    public async Task<bool> UpdateDistilledMemoryAsync(
        Guid conversationId,
        int expectedThroughSequence,
        string? summary,
        string semanticMemoryJson,
        string episodicMemoryJson,
        int throughSequence,
        CancellationToken ct = default) =>
        await db.Conversations
            .Where(x => x.Id == conversationId &&
                        x.DistilledThroughSequence == expectedThroughSequence)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.DistilledMemory, summary)
                .SetProperty(x => x.SemanticMemoryJson, semanticMemoryJson)
                .SetProperty(x => x.EpisodicMemoryJson, episodicMemoryJson)
                .SetProperty(x => x.DistilledThroughSequence, throughSequence), ct) > 0;
}
