namespace RP.Rag.Infrastructure.Agents.Providers.OpenAiCompatible;

public sealed class OpenAiCompatibleOptions
{
    public const string SectionName = "OpenAiCompatible";

    /// <summary>Base URL including API version, e.g. https://api.example.com/v1/</summary>
    public string BaseUrl { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 120;
    public double Temperature { get; set; } = 0.2;
    public int MaxTokens { get; set; } = 2048;
}
