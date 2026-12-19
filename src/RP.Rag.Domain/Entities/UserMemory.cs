namespace RP.Rag.Domain.Entities;

/// <summary>Cross-conversation, source-backed memory scoped to one authenticated user.</summary>
public sealed class UserMemory
{
    public string UserId { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string? CustomSummary { get; set; }
    public string? CustomInstructions { get; set; }
    public string? SemanticMemoryJson { get; set; }
    public string? EpisodicMemoryJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
