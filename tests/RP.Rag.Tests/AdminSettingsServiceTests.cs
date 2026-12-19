using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RP.Rag.Infrastructure.Admin;
using RP.Rag.Infrastructure.Agents;
using RP.Rag.Infrastructure.Conversations;
using RP.Rag.Infrastructure.Tracing;
using RP.RAG.Infrastructure.Ask;
using Xunit;

namespace RP.Rag.Tests;

public sealed class AdminSettingsServiceTests : IDisposable
{
    private readonly string _tempDir;

    public AdminSettingsServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "rprag-admin-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { /* best effort */ }
    }

    private AdminSettingsService CreateService(IConfigurationRoot config)
    {
        var env = new Mock<IHostEnvironment>();
        env.SetupGet(x => x.ContentRootPath).Returns(_tempDir);

        return new AdminSettingsService(
            config,
            TestOptions.Monitor(new AgentOptions()),
            TestOptions.Monitor(new AskOptions()),
            TestOptions.Monitor(new ConversationOptions()),
            TestOptions.Monitor(new TracingOptions()),
            env.Object,
            NullLogger<AdminSettingsService>.Instance);
    }

    [Fact]
    public async Task Save_writes_settings_to_appsettings_and_preserves_other_sections()
    {
        var path = Path.Combine(_tempDir, "appsettings.json");
        await File.WriteAllTextAsync(path, """
        {
          "AppUsers": [ { "UserId": "u001", "Username": "rpouya", "Password": "123456" } ],
          "Unrelated": { "Keep": "me" }
        }
        """);

        var config = new Mock<IConfigurationRoot>();
        var service = CreateService(config.Object);

        var model = service.GetCurrent();
        model.AgentMaxToolCalls = 12;

        await service.SaveAsync(model);

        var json = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        Assert.Equal(12, json.RootElement.GetProperty("Agent").GetProperty("MaxToolCalls").GetInt32());
        Assert.Equal("rpouya", json.RootElement.GetProperty("AppUsers")[0].GetProperty("Username").GetString());
        Assert.Equal("me", json.RootElement.GetProperty("Unrelated").GetProperty("Keep").GetString());
        config.Verify(x => x.Reload(), Times.Once);
    }

    [Fact]
    public async Task Save_rejects_non_positive_agent_rounds()
    {
        var config = new Mock<IConfigurationRoot>();
        var service = CreateService(config.Object);
        var model = service.GetCurrent();
        model.AgentMaxRounds = 0;

        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync(model));
    }
}
