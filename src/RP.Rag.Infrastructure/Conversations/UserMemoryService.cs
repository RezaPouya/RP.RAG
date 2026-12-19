using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RP.Rag.Application.Conversations;
using RP.Rag.Application.Conversations.Models;
using RP.Rag.Domain.Entities;
using RP.Rag.Infrastructure.Data;

namespace RP.Rag.Infrastructure.Conversations;

/// <summary>
/// Aggregates the source-backed semantic and episodic memory already distilled per conversation
/// into one cross-conversation, user-scoped memory snapshot.
/// </summary>
public sealed class UserMemoryService(
    IDbContextFactory<RpRagDbContext> dbFactory,
    IOptionsMonitor<ConversationOptions> options,
    ILogger<UserMemoryService> logger) : IUserMemoryService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IOptionsMonitor<ConversationOptions> _optionsMonitor = options;
    private ConversationOptions _options => _optionsMonitor.CurrentValue;

    public async Task<UserMemorySnapshot> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var row = await db.UserMemories.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        if (row is null)
            return new UserMemorySnapshot(userId, null, [], [], default, null, null);

        return new UserMemorySnapshot(
            row.UserId,
            row.Summary,
            ReadJson<UserMemoryFact>(row.SemanticMemoryJson),
            ReadJson<UserMemoryEpisode>(row.EpisodicMemoryJson),
            row.UpdatedAt,
            row.CustomSummary,
            row.CustomInstructions);
    }

    public async Task<UserMemorySnapshot> RefreshAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var conversations = await db.Conversations.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.UpdatedAt)
            .Select(x => new
            {
                x.Id,
                x.UpdatedAt,
                x.SemanticMemoryJson,
                x.EpisodicMemoryJson
            })
            .ToListAsync(cancellationToken);

        var facts = new Dictionary<string, UserMemoryFact>(StringComparer.OrdinalIgnoreCase);
        var episodes = new Dictionary<string, UserMemoryEpisode>(StringComparer.OrdinalIgnoreCase);

        foreach (var conversation in conversations)
        {
            foreach (var item in ReadJson<SemanticMemoryItem>(conversation.SemanticMemoryJson))
            {
                if (string.IsNullOrWhiteSpace(item.Key) || string.IsNullOrWhiteSpace(item.Value))
                    continue;

                var key = item.Key.Trim();
                if (facts.ContainsKey(key))
                    continue; // Conversations are ordered newest-first, so the newest statement wins.

                facts[key] = new UserMemoryFact(
                    key,
                    item.Value.Trim(),
                    item.Evidence?.Trim() ?? string.Empty,
                    conversation.Id,
                    conversation.UpdatedAt);
            }

            foreach (var item in ReadJson<EpisodicMemoryItem>(conversation.EpisodicMemoryJson))
            {
                if (string.IsNullOrWhiteSpace(item.Summary))
                    continue;

                var key = item.Summary.Trim();
                if (episodes.ContainsKey(key))
                    continue;

                episodes[key] = new UserMemoryEpisode(
                    key,
                    item.Evidence?.Trim() ?? string.Empty,
                    conversation.Id,
                    item.OccurredAt);
            }
        }

        var boundedFacts = facts.Values
            .OrderByDescending(x => x.UpdatedAt)
            .Take(_options.MaxSemanticFacts)
            .ToList();

        var boundedEpisodes = episodes.Values
            .OrderByDescending(x => x.OccurredAt)
            .Take(_options.MaxEpisodes)
            .ToList();

        var summary = BuildSummary(boundedFacts, boundedEpisodes);
        var now = DateTime.UtcNow;

        var row = await db.UserMemories.SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (row is null)
        {
            row = new UserMemory { UserId = userId, CreatedAt = now };
            db.UserMemories.Add(row);
        }

        row.Summary = summary;
        row.SemanticMemoryJson = JsonSerializer.Serialize(boundedFacts, JsonOptions);
        row.EpisodicMemoryJson = JsonSerializer.Serialize(boundedEpisodes, JsonOptions);
        row.UpdatedAt = now;

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Refreshed user memory for {UserId}: {Facts} facts, {Episodes} episodes.",
            userId, boundedFacts.Count, boundedEpisodes.Count);

        return new UserMemorySnapshot(userId, summary, boundedFacts, boundedEpisodes, now, row.CustomSummary, row.CustomInstructions);
    }

    public async Task<UserMemorySnapshot> UpdateCustomAsync(
        string userId,
        string? customSummary,
        string? customInstructions,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var row = await db.UserMemories.SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (row is null)
        {
            row = new UserMemory { UserId = userId, CreatedAt = now };
            db.UserMemories.Add(row);
        }

        row.CustomSummary = Normalize(customSummary);
        row.CustomInstructions = Normalize(customInstructions);
        row.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);

        return new UserMemorySnapshot(
            row.UserId,
            row.Summary,
            ReadJson<UserMemoryFact>(row.SemanticMemoryJson),
            ReadJson<UserMemoryEpisode>(row.EpisodicMemoryJson),
            row.UpdatedAt,
            row.CustomSummary,
            row.CustomInstructions);
    }

    public async Task ClearAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.UserMemories.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<bool> RemoveFactAsync(string userId, string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var row = await db.UserMemories.SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (row is null)
            return false;

        var facts = ReadJson<UserMemoryFact>(row.SemanticMemoryJson)
            .Where(x => !x.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var episodes = ReadJson<UserMemoryEpisode>(row.EpisodicMemoryJson);

        row.SemanticMemoryJson = JsonSerializer.Serialize(facts, JsonOptions);
        row.Summary = BuildSummary(facts, episodes);
        row.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private string BuildSummary(IReadOnlyList<UserMemoryFact> facts, IReadOnlyList<UserMemoryEpisode> episodes)
    {
        var summary = string.Join("\n",
            facts.Select(x => $"Preference or fact ({x.Key}): {x.Value}")
                .Concat(episodes.Select(x => $"Episode: {x.Summary}")));

        if (summary.Length > _options.MaxDistilledMemoryCharacters)
            summary = summary[.._options.MaxDistilledMemoryCharacters];

        return summary;
    }

    private static IReadOnlyList<T> ReadJson<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            return JsonSerializer.Deserialize<List<T>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        return trimmed.Length > 4000 ? trimmed[..4000] : trimmed;
    }
}
