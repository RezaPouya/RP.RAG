using Microsoft.Extensions.Options;
using RP.RAG.Application.Ask;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace RP.Rag.Infrastructure.DeepSeeks;

public sealed class DeepSeekAnswerGenerator(IHttpClientFactory httpFactory, IOptions<DeepSeekOptions> options) : IAnswerGenerator
{
    private readonly HttpClient _http = httpFactory.CreateClient("DeepSeek");
    private readonly DeepSeekOptions _options = options.Value;
    public string ModelName => _options.GenerationModel;

    public async Task<string> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct = default)
        => (await GenerateWithUsageAsync(systemPrompt, userPrompt, ct)).Content;

    public async Task<AnswerGenerationResult> GenerateWithUsageAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException(
                "DeepSeek:ApiKey is not configured. Set DeepSeek__ApiKey or the corresponding user secret before requesting generation.");

        var request = new ChatRequest
        {
            Model = _options.GenerationModel,
            Stream = false,
            Temperature = _options.Temperature,
            MaxTokens = _options.MaxTokens,
            Messages =
            [
                new ChatMessage { Role = "system", Content = systemPrompt },
                new ChatMessage { Role = "user", Content = userPrompt }
            ]
        };

        using var response = await _http.PostAsJsonAsync("chat/completions", request, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(
                $"DeepSeek returned {(int)response.StatusCode}: {body}",
                inner: null,
                statusCode: response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
        var content = result?.Choices?.FirstOrDefault()?.Message?.Content;

        if (string.IsNullOrWhiteSpace(content))
            throw new InvalidOperationException("DeepSeek returned an empty answer.");

        var usage = result?.Usage is { } u
            ? new TokenUsage(u.PromptTokens, u.CompletionTokens, u.TotalTokens > 0 ? u.TotalTokens : u.PromptTokens + u.CompletionTokens)
            : TokenUsage.Estimate(systemPrompt + "\n" + userPrompt, content);

        return new AnswerGenerationResult(content.Trim(), usage);
    }

    private sealed class ChatRequest
    {
        [JsonPropertyName("model")] public string Model { get; set; } = "";
        [JsonPropertyName("stream")] public bool Stream { get; set; }
        [JsonPropertyName("temperature")] public double Temperature { get; set; }
        [JsonPropertyName("max_tokens")] public int MaxTokens { get; set; }
        [JsonPropertyName("messages")] public List<ChatMessage> Messages { get; set; } = new();
    }

    private sealed class ChatMessage
    {
        [JsonPropertyName("role")] public string Role { get; set; } = "";
        [JsonPropertyName("content")] public string Content { get; set; } = "";
    }

    private sealed class ChatResponse
    {
        [JsonPropertyName("choices")] public List<Choice>? Choices { get; set; }
        [JsonPropertyName("usage")] public ChatUsage? Usage { get; set; }
    }

    private sealed class Choice
    {
        [JsonPropertyName("message")] public ChatMessage? Message { get; set; }
    }

    private sealed class ChatUsage
    {
        [JsonPropertyName("prompt_tokens")] public int PromptTokens { get; set; }
        [JsonPropertyName("completion_tokens")] public int CompletionTokens { get; set; }
        [JsonPropertyName("total_tokens")] public int TotalTokens { get; set; }
    }
}

