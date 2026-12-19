using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RP.Rag.Infrastructure.Admin;
using RP.Rag.Infrastructure.Agents;
using RP.Rag.Infrastructure.Conversations;
using RP.Rag.Infrastructure.Layas;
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
            TestOptions.Monitor(new LayaOptions()),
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
          "Laya": { "Url": "http://localhost:8090", "OutOfScopeThreshold": 0.85 }
        }
        """);

        var config = new Mock<IConfigurationRoot>();
        var service = CreateService(config.Object);

        var model = service.GetCurrent();
        model.OutOfScopeThreshold = 0.42;
        model.OutOfScopeInstruction = "custom scope instruction";
        model.AgentMaxToolCalls = 12;

        await service.SaveAsync(model);

        var json = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        Assert.Equal(0.42, json.RootElement.GetProperty("Laya").GetProperty("OutOfScopeThreshold").GetDouble(), 3);
        Assert.Equal("custom scope instruction", json.RootElement.GetProperty("Laya").GetProperty("OutOfScopeInstruction").GetString());
        Assert.Equal(12, json.RootElement.GetProperty("Agent").GetProperty("MaxToolCalls").GetInt32());
        Assert.Equal("http://localhost:8090", json.RootElement.GetProperty("Laya").GetProperty("Url").GetString());
        Assert.Equal("rpouya", json.RootElement.GetProperty("AppUsers")[0].GetProperty("Username").GetString());
        config.Verify(x => x.Reload(), Times.Once);
    }

    [Fact]
    public async Task Save_rejects_out_of_range_threshold()
    {
        var config = new Mock<IConfigurationRoot>();
        var service = CreateService(config.Object);
        var model = service.GetCurrent();
        model.OutOfScopeThreshold = 1.5;

        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync(model));
    }
}
