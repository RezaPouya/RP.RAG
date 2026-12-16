namespace RP.Rag.Infrastructure.DeepSeeks;

public sealed class DeepSeekOptions
{
    public const string SectionName = "DeepSeek";

    public string Url { get; set; } = "https://api.gapgpt.ir/v1";
    public string ApiKey { get; set; } = "";
    public string GenerationModel { get; set; } = "deepseek-v4.1-flash";
    public double Temperature { get; set; } = 0.2;
    public int RequestTimeoutSeconds { get; set; } = 120;
    public int MaxTokens { get; set; } = 2048;
}

