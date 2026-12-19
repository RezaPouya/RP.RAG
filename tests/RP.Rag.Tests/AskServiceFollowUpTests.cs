using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using RP.Rag.Application.Agents;
using RP.Rag.Application.Agents.Models;
using RP.Rag.Application.Conversations;
using RP.Rag.Application.Conversations.Models;
using RP.Rag.Application.Guardrails;
using RP.Rag.Application.Shopping;
using RP.Rag.Application.Shopping.Models;
using RP.Rag.Application.Tracing;
using RP.Rag.Application.Tracing.Models;
using RP.Rag.Domain.Identity;
using RP.Rag.Infrastructure.Agents;
using RP.Rag.Infrastructure.Ask;
using RP.RAG.Infrastructure.Ask;
using RP.RAG.Application.Ask;
using RP.RAG.Application.Catalog;
using RP.RAG.Application.Search;
using RP.RAG.Application.Search.Models;
using Xunit;

namespace RP.Rag.Tests;

public sealed class AskServiceFollowUpTests
{
    [Fact]
    public async Task AskService_injects_previous_turn_products_into_prompt()
    {
        var conversationId = Guid.NewGuid();
        var previousProductIds = new[] { 12, 15 };

        var memory = new ConversationMemory(
            conversationId,
            2,
            null,
            [
                new ConversationMessageDto(1, "user", "recommend a work setup", DateTime.UtcNow),
                new ConversationMessageDto(2, "assistant", "[1] Laptop ... [2] Mouse ...", DateTime.UtcNow, previousProductIds)
            ]);

        var conversationMemory = new Mock<IConversationMemoryService>();
        conversationMemory.Setup(x => x.GetAsync("u001", conversationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationDetails(conversationId, DateTime.UtcNow, DateTime.UtcNow, 2, null, []));
        conversationMemory.Setup(x => x.GetMemoryAsync(conversationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(memory);
        conversationMemory.Setup(x => x.AddMessageAsync(
                conversationId,
                It.IsAny<ConversationMessageRole>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<int>?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);

        var catalog = new Mock<IProductCatalogService>();
        catalog.Setup(x => x.GetCardsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, ProductCard>
            {
                [12] = new ProductCard { ProductId = 12, Sku = "SKU-12", Name = "Ionic Studio Student Laptop", CategoryName = "Laptop", Price = 999m, StockCount = 4 },
                [15] = new ProductCard { ProductId = 15, Sku = "SKU-15", Name = "Jetstream Neo 3 Travel Mouse", CategoryName = "Mouse", Price = 49m, StockCount = 10 }
            });

        var hybrid = new Mock<IHybridSearch>();
        hybrid.Setup(x => x.RetrieveAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(HybridRetrieval.Empty("q"));

        var guardrail = new Mock<IPromptGuardrail>();
        guardrail.Setup(x => x.EvaluateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromptGuardrailResult(true));

        var userMemory = new Mock<IUserMemoryService>();
        userMemory.Setup(x => x.GetAsync("u001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserMemorySnapshot("u001", null, [], [], DateTime.UtcNow));
        userMemory.Setup(x => x.RefreshAsync("u001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserMemorySnapshot("u001", null, [], [], DateTime.UtcNow));

        var shopping = new Mock<IShoppingService>();
        shopping.Setup(x => x.GetCartAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ShoppingCartDto(Guid.NewGuid(), [], 0, 0));
        shopping.Setup(x => x.GetBookmarksAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns("u001");
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        currentUser.Setup(x => x.RequireUserId()).Returns("u001");

        string? capturedUserPrompt = null;
        var orchestrator = new Mock<IAgentOrchestrator>();
        orchestrator.Setup(x => x.ExecuteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((_, prompt, _) => capturedUserPrompt = prompt)
            .ReturnsAsync(new AgentExecutionResult("Done.", "test-model", 0, Usage: new TokenUsage(10, 5, 15)));

        AssistantTraceRecord? capturedTrace = null;
        var traces = new Mock<IAssistantTraceService>();
        traces.Setup(x => x.RecordAsync(It.IsAny<AssistantTraceRecord>(), It.IsAny<CancellationToken>()))
            .Callback<AssistantTraceRecord, CancellationToken>((record, _) => capturedTrace = record)
            .ReturnsAsync(Guid.NewGuid());

        var service = new AskService(
            hybrid.Object,
            catalog.Object,
            new Mock<IAnswerGeneratorResolver>().Object,
            orchestrator.Object,
            TestOptions.Monitor(new AgentOptions { Enabled = true }),
            guardrail.Object,
            conversationMemory.Object,
            userMemory.Object,
            traces.Object,
            shopping.Object,
            currentUser.Object,
            new PromptBuilder(),
            TestOptions.Monitor(new AskOptions()),
            NullLogger<AskService>.Instance);

        var response = await service.AskAsync(
            "add all of these to my bookmarks, then add best pair to cart for me",
            conversationId: conversationId);

        Assert.False(response.IsBlocked);
        Assert.NotNull(capturedUserPrompt);
        Assert.Contains("<previous_turn_products>", capturedUserPrompt);
        Assert.Contains("[1] Ionic Studio Student Laptop | Product ID: 12", capturedUserPrompt);
        Assert.Contains("[2] Jetstream Neo 3 Travel Mouse | Product ID: 15", capturedUserPrompt);
        Assert.Contains("<previous_turn_products>", capturedTrace!.UserPrompt);
    }
}
