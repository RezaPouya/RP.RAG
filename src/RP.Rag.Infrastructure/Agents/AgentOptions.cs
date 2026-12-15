namespace RP.Rag.Infrastructure.Agents;

public sealed class AgentOptions
{
    public const string SectionName = "Agent";

    public bool Enabled { get; set; }
    public int MaxRounds { get; set; } = 5;
    public int MaxToolCalls { get; set; } = 8;
    public int MaxExecutionSeconds { get; set; } = 120;
    public int MaxToolResultCharacters { get; set; } = 12000;
}
