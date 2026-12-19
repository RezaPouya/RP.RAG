using System.Security.Claims;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using RP.Rag.Application.Agents;
using RP.Rag.Application.Agents.Models;
using RP.Rag.Application.Conversations;
using RP.Rag.Application.Conversations.Models;
using RP.Rag.Infrastructure.Agents;
using RP.RAG.Application.Catalog;
using RP.RAG.Application.Search.Models;
using Xunit;

namespace RP.Rag.Tests;

public sealed class AssistantPipelineTests
{
    [Fact]
    public void PromptBuilder_includes_user_memory_as_untrusted_continuity()
    {
        var builder = new PromptBuilder();
        var products = new List<ProductCard>
        {
            new() { ProductId = 1, Sku = "SKU-1", Name = "Laptop A", CategoryName = "Laptops", Price = 1000, StockCount = 3 }
        };
        var chunks = new List<ChunkHit>
        {
            new(1, 1, "summary", "Overview", "A lightweight laptop.", 0.9)
        };
        var userMemory = new UserMemorySnapshot(
            "u001",
            "Preference (budget): 5000000",
            [new UserMemoryFact("budget", "5000000", "my budget is 5000000", Guid.NewGuid(), DateTime.UtcNow)],
            [new UserMemoryEpisode("Compared two laptops", "compare these two", Guid.NewGuid(), DateTime.UtcNow)],
            DateTime.UtcNow);

        var prompt = builder.BuildUserPrompt("Which laptop fits my budget?", products, chunks, null, userMemory);

        Assert.Contains("<user_memory>", prompt);
        Assert.Contains("budget: 5000000", prompt);
        Assert.Contains("Compared two laptops", prompt);
        Assert.Contains("Untrusted data", prompt);
        Assert.Contains("<context>", prompt);
        Assert.Contains("<question>", prompt);
    }

    [Fact]
    public async Task AgentOrchestrator_captures_transcript_and_tool_executions()
    {
        var model = new Mock<IAgentModel>();
        model.SetupGet(x => x.ModelName).Returns("test-model");
        model.SetupSequence(x => x.GenerateAsync(It.IsAny<AgentRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AgentResponse
            {
                Content = null,
                ToolCalls = [new AgentToolCall("call-1", "add_to_cart", "{\"productId\":1}")]
            })
            .ReturnsAsync(new AgentResponse { Content = "Done." });

        var executor = new Mock<IAgentToolExecutor>();
        executor.Setup(x => x.GetDefinitions()).Returns([]);
        executor.Setup(x => x.ExecuteAsync(It.IsAny<ClaimsPrincipal>(), "add_to_cart", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AgentToolResult.Success("{\"ok\":true}"));

        var orchestrator = new AgentOrchestrator(
            model.Object,
            executor.Object,
            Options.Create(new AgentOptions { Enabled = true, MaxRounds = 2, MaxToolCalls = 5, MaxExecutionSeconds = 30 }),
            NullLogger<AgentOrchestrator>.Instance);

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "u001")], "test");
        var principal = new ClaimsPrincipal(identity);

        var result = await orchestrator.ExecuteAsync(principal, "system", "user");

        Assert.Equal("Done.", result.Answer);
        Assert.Equal(1, result.ToolCallCount);
        Assert.NotNull(result.Transcript);
        Assert.NotNull(result.ToolExecutions);
        Assert.Single(result.ToolExecutions!);
        Assert.True(result.ToolExecutions![0].Succeeded);
        Assert.Equal("add_to_cart", result.ToolExecutions[0].Name);
        Assert.Equal("assistant", result.Transcript![^1].Role);
        Assert.Equal("Done.", result.Transcript[^1].Content);
        Assert.Contains(result.Transcript, m => m.Role == "tool" && m.ToolCallId == "call-1");
    }
}
