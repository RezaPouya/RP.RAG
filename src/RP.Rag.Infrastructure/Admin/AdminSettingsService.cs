using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RP.Rag.Infrastructure.Agents;
using RP.Rag.Infrastructure.Conversations;
using RP.Rag.Infrastructure.Tracing;
using RP.RAG.Infrastructure.Ask;

namespace RP.Rag.Infrastructure.Admin;

public sealed class AdminSettingsModel
{
    // Agent
    public bool AgentEnabled { get; set; }
    public int AgentMaxRounds { get; set; }
    public int AgentMaxToolCalls { get; set; }
    public int AgentMaxExecutionSeconds { get; set; }
    public int AgentMaxToolResultCharacters { get; set; }

    // Ask
    public int AskTopProducts { get; set; }
    public int AskChunksPerProduct { get; set; }
    public int AskMaxQuestionLength { get; set; }

    // Conversation memory
    public int MemoryRecentMessages { get; set; }
    public int MemoryDistillAfterMessageCount { get; set; }
    public int MemoryMaxDistilledMemoryCharacters { get; set; }
    public int MemoryMaxSemanticFacts { get; set; }
    public int MemoryMaxEpisodes { get; set; }

    // Tracing
    public bool TracingFileEnabled { get; set; }
    public string TracingDirectory { get; set; } = "logs/traces";
    public int TracingRecentTake { get; set; }
}

/// <summary>
/// Reads the effective guardrail/pipeline settings and persists admin edits back to
/// appsettings.json, then reloads configuration so IOptionsMonitor consumers pick them up
/// without a restart.
/// </summary>
public sealed class AdminSettingsService(
    IConfiguration configuration,
    IOptionsMonitor<AgentOptions> agent,
    IOptionsMonitor<AskOptions> ask,
    IOptionsMonitor<ConversationOptions> memory,
    IOptionsMonitor<TracingOptions> tracing,
    IHostEnvironment environment,
    ILogger<AdminSettingsService> logger)
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string SettingsFilePath => Path.Combine(environment.ContentRootPath, "appsettings.json");

    public AdminSettingsModel GetCurrent()
    {
        var a = agent.CurrentValue;
        var q = ask.CurrentValue;
        var m = memory.CurrentValue;
        var t = tracing.CurrentValue;

        return new AdminSettingsModel
        {
            AgentEnabled = a.Enabled,
            AgentMaxRounds = a.MaxRounds,
            AgentMaxToolCalls = a.MaxToolCalls,
            AgentMaxExecutionSeconds = a.MaxExecutionSeconds,
            AgentMaxToolResultCharacters = a.MaxToolResultCharacters,

            AskTopProducts = q.TopProducts,
            AskChunksPerProduct = q.ChunksPerProduct,
            AskMaxQuestionLength = q.MaxQuestionLength,

            MemoryRecentMessages = m.RecentMessages,
            MemoryDistillAfterMessageCount = m.DistillAfterMessageCount,
            MemoryMaxDistilledMemoryCharacters = m.MaxDistilledMemoryCharacters,
            MemoryMaxSemanticFacts = m.MaxSemanticFacts,
            MemoryMaxEpisodes = m.MaxEpisodes,

            TracingFileEnabled = t.FileEnabled,
            TracingDirectory = t.Directory,
            TracingRecentTake = t.RecentTake
        };
    }

    public async Task<AdminSettingsModel> SaveAsync(AdminSettingsModel model, CancellationToken ct = default)
    {
        Validate(model);

        var path = SettingsFilePath;
        JsonObject root;
        if (File.Exists(path))
        {
            root = JsonNode.Parse(await File.ReadAllTextAsync(path, ct)) as JsonObject ?? new JsonObject();
        }
        else
        {
            root = new JsonObject();
        }

        SetSection(root, AgentOptions.SectionName, o =>
        {
            o["Enabled"] = model.AgentEnabled;
            o["MaxRounds"] = model.AgentMaxRounds;
            o["MaxToolCalls"] = model.AgentMaxToolCalls;
            o["MaxExecutionSeconds"] = model.AgentMaxExecutionSeconds;
            o["MaxToolResultCharacters"] = model.AgentMaxToolResultCharacters;
        });

        SetSection(root, AskOptions.SectionName, o =>
        {
            o["TopProducts"] = model.AskTopProducts;
            o["ChunksPerProduct"] = model.AskChunksPerProduct;
            o["MaxQuestionLength"] = model.AskMaxQuestionLength;
        });

        SetSection(root, ConversationOptions.SectionName, o =>
        {
            o["RecentMessages"] = model.MemoryRecentMessages;
            o["DistillAfterMessageCount"] = model.MemoryDistillAfterMessageCount;
            o["MaxDistilledMemoryCharacters"] = model.MemoryMaxDistilledMemoryCharacters;
            o["MaxSemanticFacts"] = model.MemoryMaxSemanticFacts;
            o["MaxEpisodes"] = model.MemoryMaxEpisodes;
        });

        SetSection(root, TracingOptions.SectionName, o =>
        {
            o["FileEnabled"] = model.TracingFileEnabled;
            o["Directory"] = model.TracingDirectory.Trim();
            o["RecentTake"] = model.TracingRecentTake;
        });

        await File.WriteAllTextAsync(path, root.ToJsonString(WriteOptions), ct);

        if (configuration is IConfigurationRoot rootConfig)
        {
            rootConfig.Reload();
        }

        logger.LogInformation("Admin settings saved to {Path} and configuration reloaded.", path);
        return GetCurrent();
    }

    private static void Validate(AdminSettingsModel m)
    {
        static void PositiveInt(int value, string name)
        {
            if (value <= 0) throw new ArgumentException($"{name} must be a positive integer.");
        }
        static void NonNegativeInt(int value, string name)
        {
            if (value < 0) throw new ArgumentException($"{name} cannot be negative.");
        }

        PositiveInt(m.AgentMaxRounds, "Agent max rounds");
        PositiveInt(m.AgentMaxToolCalls, "Agent max tool calls");
        PositiveInt(m.AgentMaxExecutionSeconds, "Agent max execution seconds");
        PositiveInt(m.AgentMaxToolResultCharacters, "Agent max tool result characters");

        PositiveInt(m.AskTopProducts, "Ask top products");
        PositiveInt(m.AskChunksPerProduct, "Ask chunks per product");
        PositiveInt(m.AskMaxQuestionLength, "Ask max question length");

        NonNegativeInt(m.MemoryDistillAfterMessageCount, "Memory distill threshold");
        PositiveInt(m.MemoryRecentMessages, "Memory recent messages");
        PositiveInt(m.MemoryMaxDistilledMemoryCharacters, "Memory max distilled characters");
        PositiveInt(m.MemoryMaxSemanticFacts, "Memory max semantic facts");
        PositiveInt(m.MemoryMaxEpisodes, "Memory max episodes");

        PositiveInt(m.TracingRecentTake, "Tracing recent take");
        if (string.IsNullOrWhiteSpace(m.TracingDirectory)) throw new ArgumentException("Tracing directory is required.");
    }

    private static void SetSection(JsonObject root, string section, Action<JsonObject> apply)
    {
        if (root[section] is not JsonObject obj)
        {
            obj = new JsonObject();
            root[section] = obj;
        }
        apply(obj);
    }
}
