using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using RP.Rag.Application.Agents;
using RP.Rag.Application.Agents.Models;
using RP.RAG.Application.Ask;

namespace RP.Rag.Infrastructure.Agents.Providers.OpenAiCompatible;

/// <summary>Adapter for providers implementing the OpenAI Chat Completions tools contract.</summary>
public sealed class OpenAiCompatibleAgentModel(
    HttpClient httpClient,
    IOptions<OpenAiCompatibleOptions> options) : IAgentModel
{
    private readonly OpenAiCompatibleOptions _options = options.Value;

    public string ModelName => _options.Model;

    public async Task<AgentResponse> GenerateAsync(
        AgentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Messages.Count == 0)
            throw new ArgumentException("At least one message is required.", nameof(request));
        if (_options.RequireApiKey && string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException(
                "OpenAiCompatible:ApiKey is not configured. Set OpenAiCompatible__ApiKey before using the agent.");

        var payload = new ChatCompletionRequest
        {
            Model = _options.Model,
            Stream = false,
            Temperature = _options.Temperature,
            MaxTokens = _options.MaxTokens,
            Messages = request.Messages.Select(ToProviderMessage).ToList(),
            Tools = request.Tools.Count == 0 ? null : request.Tools.Select(ToProviderTool).ToList(),
            ToolChoice = request.Tools.Count == 0 ? null : request.ToolChoice
        };

        using var response = await httpClient.PostAsJsonAsync(
            "chat/completions", payload, OpenAiCompatibleJson.SerializerOptions, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            // Avoid logging or returning credentials; provider error body is retained for server-side diagnostics.
            throw new HttpRequestException(
                $"OpenAI-compatible provider returned {(int)response.StatusCode} ({response.StatusCode}): {Limit(body, 2000)}",
                inner: null,
                statusCode: response.StatusCode);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;

        if (!root.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0)
            throw new InvalidOperationException("Provider response does not contain choices.");

        var choice = choices[0];
        var finishReason = GetString(choice, "finish_reason");
        if (!choice.TryGetProperty("message", out var message))
            throw new InvalidOperationException("Provider response does not contain a message.");

        var content = GetString(message, "content");
        var toolCalls = new List<AgentToolCall>();

        if (message.TryGetProperty("tool_calls", out var calls) && calls.ValueKind == JsonValueKind.Array)
        {
            foreach (var call in calls.EnumerateArray())
            {
                var id = GetString(call, "id");
                if (string.IsNullOrWhiteSpace(id))
                    throw new InvalidOperationException("Provider returned a tool call without an id.");

                if (!call.TryGetProperty("function", out var function))
                    throw new InvalidOperationException("Provider returned a tool call without a function.");

                var name = GetString(function, "name");
                var arguments = GetString(function, "arguments");
                if (string.IsNullOrWhiteSpace(name) || arguments is null)
                    throw new InvalidOperationException("Provider returned an incomplete tool call.");

                // Validate JSON syntax here. Schema and business validation are performed by the tool executor.
                using var argsDocument = JsonDocument.Parse(arguments);
                if (argsDocument.RootElement.ValueKind != JsonValueKind.Object)
                    throw new InvalidOperationException("Tool arguments must be a JSON object.");

                toolCalls.Add(new AgentToolCall(id, name, arguments));
            }
        }

        if (toolCalls.Count == 0 && string.IsNullOrWhiteSpace(content))
            throw new InvalidOperationException($"Provider returned neither content nor tool calls (finish_reason={finishReason ?? "unknown"}).");

        TokenUsage? usage = null;
        if (root.TryGetProperty("usage", out var usageElement) && usageElement.ValueKind == JsonValueKind.Object)
        {
            var promptTokens = GetInt(usageElement, "prompt_tokens");
            var completionTokens = GetInt(usageElement, "completion_tokens");
            var totalTokens = GetInt(usageElement, "total_tokens");
            if (totalTokens == 0)
                totalTokens = promptTokens + completionTokens;
            usage = new TokenUsage(promptTokens, completionTokens, totalTokens);
        }

        return new AgentResponse
        {
            Content = content,
            ToolCalls = toolCalls,
            FinishReason = finishReason,
            Usage = usage
        };
    }

    private static int GetInt(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.Number)
            return 0;
        return value.TryGetInt32(out var number) ? number : 0;
    }

    private static ProviderMessage ToProviderMessage(AgentMessage message)
    {
        var result = new ProviderMessage
        {
            Role = message.Role,
            Content = message.Content,
            ToolCallId = message.ToolCallId
        };

        if (message.ToolCalls is { Count: > 0 })
        {
            result.ToolCalls = message.ToolCalls.Select(call => new ProviderToolCall
            {
                Id = call.Id,
                Type = "function",
                Function = new ProviderFunctionCall
                {
                    Name = call.Name,
                    Arguments = call.ArgumentsJson
                }
            }).ToList();
        }

        return result;
    }

    private static ProviderTool ToProviderTool(AgentToolDefinition definition)
    {
        using var schema = JsonDocument.Parse(definition.ParametersJson);
        if (schema.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException($"Tool schema '{definition.Name}' must be a JSON object.");

        return new ProviderTool
        {
            Type = "function",
            Function = new ProviderFunction
            {
                Name = definition.Name,
                Description = definition.Description,
                Parameters = schema.RootElement.Clone()
            }
        };
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static string Limit(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private sealed class ChatCompletionRequest
    {
        [JsonPropertyName("model")] public string Model { get; init; } = "";
        [JsonPropertyName("stream")] public bool Stream { get; init; }
        [JsonPropertyName("temperature")] public double Temperature { get; init; }
        [JsonPropertyName("max_tokens")] public int MaxTokens { get; init; }
        [JsonPropertyName("messages")] public List<ProviderMessage> Messages { get; init; } = [];
        [JsonPropertyName("tools")] public List<ProviderTool>? Tools { get; init; }
        [JsonPropertyName("tool_choice")] public string? ToolChoice { get; init; }
    }

    private sealed class ProviderMessage
    {
        [JsonPropertyName("role")] public string Role { get; init; } = "";
        [JsonPropertyName("content")] public string? Content { get; init; }
        [JsonPropertyName("tool_calls")] public List<ProviderToolCall>? ToolCalls { get; set; }
        [JsonPropertyName("tool_call_id")] public string? ToolCallId { get; init; }
    }

    private sealed class ProviderToolCall
    {
        [JsonPropertyName("id")] public string Id { get; init; } = "";
        [JsonPropertyName("type")] public string Type { get; init; } = "function";
        [JsonPropertyName("function")] public ProviderFunctionCall Function { get; init; } = new();
    }

    private sealed class ProviderFunctionCall
    {
        [JsonPropertyName("name")] public string Name { get; init; } = "";
        [JsonPropertyName("arguments")] public string Arguments { get; init; } = "{}";
    }

    private sealed class ProviderTool
    {
        [JsonPropertyName("type")] public string Type { get; init; } = "function";
        [JsonPropertyName("function")] public ProviderFunction Function { get; init; } = new();
    }

    private sealed class ProviderFunction
    {
        [JsonPropertyName("name")] public string Name { get; init; } = "";
        [JsonPropertyName("description")] public string Description { get; init; } = "";
        [JsonPropertyName("parameters")] public JsonElement Parameters { get; init; }
    }
}
