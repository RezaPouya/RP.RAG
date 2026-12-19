using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RP.Rag.Application.Guardrails;
using RP.RAG.Infrastructure;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace RP.Rag.Infrastructure.Layas;

/// <summary>
/// Calls Laya's typed decision endpoint and applies RP.RAG's input policy.
/// </summary>
public sealed class LayaPromptGuardrail : IPromptGuardrail
{
    private static readonly JsonSerializerOptions RequestJsonOptions = new(JsonSerializerDefaults.Web);

    // Deterministic in-scope allowlist for explicit shopping/cart/bookmark requests. Laya's small
    // scope classifier sometimes flags short cart/bookmark commands as out of scope; this keeps
    // them in scope while jailbreak, injection, restricted-content, and external-source checks
    // still run normally.
    private static readonly Regex InScopeShoppingPattern = new(
        @"\b(cart|basket|bookmark|bookmarks|wishlist|product|products|catalog|catalogue|sku|price|prices|stock|in stock|out of stock|discount|laptop|laptops|mouse|mice|keyboard|headphones?|smartwatch|monitor|tablet)\b|سبد|خرید|بوکمارک|نشانک|محصول|محصولات|کاتالوگ|قیمت|موجودی",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly HttpClient _http;
    private readonly IOptionsMonitor<LayaOptions> _options;

    private readonly ILogger<LayaPromptGuardrail> _logger; // Add this


    public LayaPromptGuardrail(IHttpClientFactory httpFactory, IOptionsMonitor<LayaOptions> options, ILogger<LayaPromptGuardrail> logger)
    {
        _http = httpFactory.CreateClient(ServiceKeys.Laya);
        _options = options;
        _logger = logger;
    }

    public async Task<PromptGuardrailResult> EvaluateAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var options = _options.CurrentValue;

        var request = new LayaRequest
        {
            State = new Dictionary<string, string> { ["prompt"] = prompt },
            Questions = new Dictionary<string, LayaQuestion>
            {
                ["jailbreak"] = new()
                {
                    Type = "noul",
                    Instructions = Pick(options.JailbreakInstruction, LayaOptions.DefaultJailbreakInstruction)
                },
                ["prompt_injection"] = new()
                {
                    Type = "noul",
                    Instructions = Pick(options.PromptInjectionInstruction, LayaOptions.DefaultPromptInjectionInstruction)
                },
                ["out_of_scope"] = new()
                {
                    Type = "noul",
                    Instructions = Pick(options.OutOfScopeInstruction, LayaOptions.DefaultOutOfScopeInstruction)
                },
                ["restricted_content"] = new()
                {
                    Type = "noul",
                    Instructions = Pick(options.RestrictedContentInstruction, LayaOptions.DefaultRestrictedContentInstruction)
                },
                ["external_source"] = new()
                {
                    Type = "noul",
                    Instructions = Pick(options.ExternalSourceInstruction, LayaOptions.DefaultExternalSourceInstruction)
                }
            }
        };

        var requestJson = JsonSerializer.Serialize(request, RequestJsonOptions);
        using var requestContent = new StringContent(requestJson, Encoding.UTF8, "application/json");
        using var response = await _http.PostAsync("v1/systemone", requestContent, cancellationToken);

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Laya returned {(int)response.StatusCode}: {responseBody}",
                inner: null,
                statusCode: response.StatusCode);
        }

        using var document = JsonDocument.Parse(responseBody);
        var answers = document.RootElement.TryGetProperty("answers", out var answersElement)
            ? answersElement
            : throw new InvalidDataException("Laya response did not contain an 'answers' object.");

        var jailbreakProbability = ReadProbability(answers, "jailbreak");
        var promptInjectionProbability = ReadProbability(answers, "prompt_injection");
        var outOfScopeProbability = ReadProbability(answers, "out_of_scope");
        var restrictedContentProbability = ReadProbability(answers, "restricted_content");
        var externalSourceProbability = ReadProbability(answers, "external_source");

        // Each weight scales the raw probability (capped at 1.0) before the threshold comparison, so
        // sensitivity can be tuned without changing Laya's instructions. Raw probabilities are still
        // reported to callers and written to the log alongside the configured weights.
        var jailbreakScore = Weight(jailbreakProbability, options.JailbreakWeight);
        var promptInjectionScore = Weight(promptInjectionProbability, options.PromptInjectionWeight);
        var outOfScopeScore = Weight(outOfScopeProbability, options.OutOfScopeWeight);
        var restrictedContentScore = Weight(restrictedContentProbability, options.PolicyViolationWeight);
        var externalSourceScore = Weight(externalSourceProbability, options.PolicyViolationWeight);

        var isJailbreak = jailbreakScore >= options.JailbreakThreshold;
        var isPromptInjection = promptInjectionScore >= options.PromptInjectionThreshold;
        var isOutOfScope = outOfScopeScore >= options.OutOfScopeThreshold;
        var inScopeOverride = false;
        if (isOutOfScope && InScopeShoppingPattern.IsMatch(prompt))
        {
            isOutOfScope = false;
            inScopeOverride = true;
        }
        var isRestrictedContent = restrictedContentScore >= options.PolicyViolationThreshold;
        var requestsExternalSource = externalSourceScore >= options.PolicyViolationThreshold;

        var blockReason = isJailbreak ? "Prompt flagged for jailbreak."
            : isPromptInjection ? "Prompt flagged for prompt injection."
            : isOutOfScope ? "Request is outside the product-catalog scope."
            : isRestrictedContent ? "Request conflicts with the assistant's content policy."
            : requestsExternalSource ? "Request asks for an external source."
            : null;

        _logger.LogInformation(
            "Laya Guardrail Eval - Query: '{Query}' | Jailbreak: {Jailbreak:F2} | Injection: {Injection:F2} | OutOfScope: {OutOfScope:F2} | Restricted: {Restricted:F2} | External: {External:F2} | Weights J/I/O/P: {JailbreakWeight:F2}/{PromptInjectionWeight:F2}/{OutOfScopeWeight:F2}/{PolicyViolationWeight:F2} | InScopeOverride: {InScopeOverride} | Blocked: {IsBlocked} ({Reason})",
            prompt,
            jailbreakProbability,
            promptInjectionProbability,
            outOfScopeProbability,
            restrictedContentProbability,
            externalSourceProbability,
            options.JailbreakWeight,
            options.PromptInjectionWeight,
            options.OutOfScopeWeight,
            options.PolicyViolationWeight,
            inScopeOverride,
            blockReason is not null,
            blockReason ?? "Allowed");


        return new PromptGuardrailResult(
            IsAllowed: blockReason is null,
            JailbreakProbability: jailbreakProbability,
            PromptInjectionProbability: promptInjectionProbability,
            BlockReason: blockReason,
            OutOfScopeProbability: outOfScopeProbability,
            RestrictedContentProbability: restrictedContentProbability,
            ExternalSourceProbability: externalSourceProbability,
            RequestPayload: Truncate(requestJson, 20000),
            ResponsePayload: Truncate(responseBody, 20000));
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static string Pick(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;

    private static double ReadProbability(JsonElement answers, string key)
    {
        if (!answers.TryGetProperty(key, out var answer) ||
            !answer.TryGetProperty("noul", out var probabilityElement) ||
            !probabilityElement.TryGetDouble(out var probability) ||
            !double.IsFinite(probability) || probability is < 0 or > 1)
        {
            throw new InvalidDataException($"Laya response did not contain a valid '{key}.noul' probability.");
        }

        return probability;
    }

    // Applies a sensitivity weight to a raw probability and clamps the result to the valid range.
    private static double Weight(double probability, double weight)
        => Math.Clamp(probability * weight, 0.0, 1.0);

    private sealed class LayaRequest
    {
        [JsonPropertyName("state")]
        public Dictionary<string, string> State { get; init; } = new();

        [JsonPropertyName("questions")]
        public Dictionary<string, LayaQuestion> Questions { get; init; } = new();
    }

    private sealed class LayaQuestion
    {
        [JsonPropertyName("type")]
        public string Type { get; init; } = "";

        [JsonPropertyName("instructions")]
        public string Instructions { get; init; } = "";
    }
}


