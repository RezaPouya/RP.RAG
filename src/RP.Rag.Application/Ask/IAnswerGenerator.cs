namespace RP.RAG.Application.Ask;

public interface IAnswerGenerator
{
    string ModelName { get; }

    Task<string> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct = default);

    async Task<AnswerGenerationResult> GenerateWithUsageAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct = default)
    {
        var content = await GenerateAsync(systemPrompt, userPrompt, ct);
        return new AnswerGenerationResult(content, TokenUsage.Estimate(systemPrompt + "\n" + userPrompt, content));
    }
}


