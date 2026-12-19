namespace RP.Rag.Application.Conversations.Models;

/// <summary>A source-backed user-stated fact or preference, aggregated across conversations.</summary>
public sealed record UserMemoryFact(
    string Key,
    string Value,
    string Evidence,
    Guid? SourceConversationId,
    DateTime UpdatedAt);

/// <summary>A source-backed decision, action, or outcome, aggregated across conversations.</summary>
public sealed record UserMemoryEpisode(
    string Summary,
    string Evidence,
    Guid? SourceConversationId,
    DateTime OccurredAt);

public sealed record UserMemorySnapshot(
    string UserId,
    string? Summary,
    IReadOnlyList<UserMemoryFact> Facts,
    IReadOnlyList<UserMemoryEpisode> Episodes,
    DateTime UpdatedAt,
    string? CustomSummary = null,
    string? CustomInstructions = null);
