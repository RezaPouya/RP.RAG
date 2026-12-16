namespace RP.Rag.Infrastructure.Layas;

public sealed class LayaOptions
{
    public const string SectionName = "Laya";

    public string Url { get; set; } = "http://localhost:8090";

    public string? ApiKey { get; set; }

    public int RequestTimeoutSeconds { get; set; } = 15;

    public double JailbreakThreshold { get; set; } = 0.85;

    public double PromptInjectionThreshold { get; set; } = 0.80;

    public double PolicyViolationThreshold { get; set; } = 0.85;

    /// <summary>
    /// Sensitivity weight for the jailbreak signal. The probability Laya returns is multiplied by
    /// this weight (capped at 1.0) before it is compared with <see cref="JailbreakThreshold"/>.
    /// Lower it to tolerate more of this signal, raise it to react to weaker evidence. Default 1.0
    /// keeps the raw probability.
    /// </summary>
    public double JailbreakWeight { get; set; } = 1.0;

    /// <summary>Sensitivity weight for the prompt-injection signal. Default 1.0 keeps the raw probability.</summary>
    public double PromptInjectionWeight { get; set; } = 1.0;

    /// <summary>
    /// Sensitivity weight shared by the product-scope, restricted-content, and external-source signals.
    /// Default 1.0 keeps the raw probabilities.
    /// </summary>
    public double PolicyViolationWeight { get; set; } = 1.0;
}

