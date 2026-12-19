using System.Security.Claims;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using RP.Rag.Application.Agents;
using RP.Rag.Application.Agents.Models;
using RP.Rag.Application.Conversations;
using RP.Rag.Application.Conversations.Models;
using RP.Rag.Application.Shopping.Models;
using RP.Rag.Infrastructure.Agents;
using RP.RAG.Application.Ask;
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
            TestOptions.Monitor(new AgentOptions { Enabled = true, MaxRounds = 2, MaxToolCalls = 5, MaxExecutionSeconds = 30 }),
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

    [Fact]
    public void PromptBuilder_includes_custom_memory_and_shopping_state()
    {
        var builder = new PromptBuilder();
        var userMemory = new UserMemorySnapshot(
            "u001",
            null,
            [],
            [],
            DateTime.UtcNow,
            CustomSummary: "Prefers lightweight laptops.",
            CustomInstructions: "Always answer in Persian.");
        var shopping = new ShoppingContext(
            new ShoppingCartDto(Guid.NewGuid(),
                [new ShoppingCartItemDto(7, "SKU-7", "Mouse", null, 100m, 100m, false, 2, 5, 200m)],
                200m, 2),
            [new ProductCard { ProductId = 9, Sku = "SKU-9", Name = "Keyboard", CategoryName = "Accessories", Price = 300m, StockCount = 4 }]);

        var prompt = builder.BuildUserPrompt("What is in my cart?", [], [], null, userMemory, shopping);

        Assert.Contains("<user_summary>", prompt);
        Assert.Contains("Prefers lightweight laptops.", prompt);
        Assert.Contains("<user_instructions>", prompt);
        Assert.Contains("Always answer in Persian.", prompt);
        Assert.Contains("<shopping_state>", prompt);
        Assert.Contains("Product ID 7: Mouse", prompt);
        Assert.Contains("Product ID 9: Keyboard", prompt);
    }

    [Fact]
    public async Task AgentOrchestrator_accumulates_token_usage_across_rounds()
    {
        var model = new Mock<IAgentModel>();
        model.SetupGet(x => x.ModelName).Returns("test-model");
        model.SetupSequence(x => x.GenerateAsync(It.IsAny<AgentRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AgentResponse
            {
                ToolCalls = [new AgentToolCall("call-1", "get_cart", "{}")],
                Usage = new TokenUsage(100, 20, 120)
            })
            .ReturnsAsync(new AgentResponse
            {
                Content = "Your cart is empty.",
                Usage = new TokenUsage(150, 30, 180)
            });

        var executor = new Mock<IAgentToolExecutor>();
        executor.Setup(x => x.GetDefinitions()).Returns([]);
        executor.Setup(x => x.ExecuteAsync(It.IsAny<ClaimsPrincipal>(), "get_cart", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AgentToolResult.Success("{\"items\":[]}"));

        var orchestrator = new AgentOrchestrator(
            model.Object,
            executor.Object,
            TestOptions.Monitor(new AgentOptions { Enabled = true, MaxRounds = 2, MaxToolCalls = 5, MaxExecutionSeconds = 30 }),
            NullLogger<AgentOrchestrator>.Instance);

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "u001")], "test");
        var result = await orchestrator.ExecuteAsync(new ClaimsPrincipal(identity), "system", "user");

        Assert.NotNull(result.Usage);
        Assert.Equal(250, result.Usage!.PromptTokens);
        Assert.Equal(50, result.Usage.CompletionTokens);
        Assert.Equal(300, result.Usage.TotalTokens);
    }

    [Fact]
    public void PromptBuilder_includes_previous_turn_products_with_original_refs()
    {
        var builder = new PromptBuilder();
        var previous = new List<PreviousTurnProduct>
        {
            new(1, 12, new ProductCard { ProductId = 12, Sku = "SKU-12", Name = "Ionic Studio Student Laptop", CategoryName = "Laptop", Price = 999m, StockCount = 4 }),
            new(2, 15, new ProductCard { ProductId = 15, Sku = "SKU-15", Name = "Jetstream Neo 3 Travel Mouse", CategoryName = "Mouse", Price = 49m, StockCount = 10 })
        };
        var memory = new ConversationMemory(
            Guid.NewGuid(),
            2,
            null,
            [
                new ConversationMessageDto(1, "user", "recommend a work setup", DateTime.UtcNow),
                new ConversationMessageDto(2, "assistant", "[1] Ionic Studio Student Laptop ...", DateTime.UtcNow, [12, 15])
            ]);

        var prompt = builder.BuildUserPrompt("add all of these to my bookmarks", [], [], memory, null, null, previous);

        Assert.Contains("<previous_turn_products>", prompt);
        Assert.Contains("[1] Ionic Studio Student Laptop | Product ID: 12", prompt);
        Assert.Contains("[2] Jetstream Neo 3 Travel Mouse | Product ID: 15", prompt);
        Assert.Contains("NOT the current <context> numbering", prompt);
        Assert.Contains("this answer's references: [1]=12, [2]=15", prompt);
    }
}
