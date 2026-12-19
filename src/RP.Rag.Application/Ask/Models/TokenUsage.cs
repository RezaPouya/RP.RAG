namespace RP.RAG.Application.Ask;

public sealed record TokenUsage(int PromptTokens, int CompletionTokens, int TotalTokens)
{
    public static TokenUsage Empty { get; } = new(0, 0, 0);

    public static TokenUsage Add(TokenUsage left, TokenUsage right) =>
        new(left.PromptTokens + right.PromptTokens,
            left.CompletionTokens + right.CompletionTokens,
            left.TotalTokens + right.TotalTokens);

    /// <summary>Coarse fallback estimate used only when a provider does not report usage.</summary>
    public static TokenUsage Estimate(string? promptText, string? completionText)
    {
        var prompt = EstimateTokens(promptText);
        var completion = EstimateTokens(completionText);
        return new TokenUsage(prompt, completion, prompt + completion);
    }

    private static int EstimateTokens(string? text) =>
        string.IsNullOrEmpty(text) ? 0 : (int)Math.Ceiling(text.Length / 4.0);
}

public sealed record AnswerGenerationResult(string Content, TokenUsage Usage);
