namespace RP.Rag.Domain.Entities;

/// <summary>Full, step-by-step record of one assistant request, including the final LLM context.</summary>
public sealed class AssistantTrace
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid? ConversationId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Question { get; set; } = string.Empty;
    public string? Answer { get; set; }
    public string? Model { get; set; }
    public long TookMs { get; set; }
    public bool IsBlocked { get; set; }
    public string? BlockReason { get; set; }
    public bool Succeeded { get; set; }
    public string? Error { get; set; }
    public string? SystemPrompt { get; set; }
    public string? UserPrompt { get; set; }
    public string? StepsJson { get; set; }
    public string? ToolCallsJson { get; set; }
    public string? AgentTranscriptJson { get; set; }
    public string? GuardrailJson { get; set; }
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int TotalTokens { get; set; }
}
