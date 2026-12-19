namespace RP.Rag.Application.Guardrails;

/// <summary>
/// Contains the deterministic guardrail decision and the rule that produced it.
/// </summary>
public sealed record PromptGuardrailResult(
    bool IsAllowed,
    string? BlockReason = null,
    string? Category = null,
    string? MatchedRule = null);


