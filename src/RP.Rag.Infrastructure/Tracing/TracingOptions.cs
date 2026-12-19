namespace RP.Rag.Infrastructure.Tracing;

public sealed class TracingOptions
{
    public const string SectionName = "Tracing";

    /// <summary>Also append every trace as a JSON line to disk.</summary>
    public bool FileEnabled { get; set; } = true;

    /// <summary>Directory for JSONL trace files. Relative paths resolve against the process working directory.</summary>
    public string Directory { get; set; } = "logs/traces";

    public int RecentTake { get; set; } = 50;
}
