using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RP.Rag.Application.Conversations;
using RP.Rag.Infrastructure.Data;

namespace RP.Rag.Infrastructure.Conversations;

public sealed class ConversationDistillationWorker(IServiceScopeFactory scopeFactory, IOptionsMonitor<ConversationOptions> options, ILogger<ConversationDistillationWorker> logger) : BackgroundService
{
    private readonly IOptionsMonitor<ConversationOptions> _optionsMonitor = options;
    private ConversationOptions _options => _optionsMonitor.CurrentValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ConversationDistillationWorker started. Polling every 15 seconds.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<RpRagDbContext>();
                var memoryService = scope.ServiceProvider.GetRequiredService<IConversationMemoryService>();

                // Find conversations that have enough new messages to trigger distillation
                var pending = await db.Conversations
                    .Where(c => c.MessageCount - c.DistilledThroughSequence >= _options.DistillAfterMessageCount)
                    .Select(c => new { c.Id, c.UserId })
                    .ToListAsync(stoppingToken);

                if (pending.Count > 0)
                {
                    logger.LogInformation("Distilling {Count} conversations in background.", pending.Count);
                }

                var userMemory = scope.ServiceProvider.GetRequiredService<IUserMemoryService>();
                var touchedUsers = new HashSet<string>(StringComparer.Ordinal);

                foreach (var item in pending)
                {
                    if (stoppingToken.IsCancellationRequested) break;

                    try
                    {
                        // Reuses your existing LLM extraction logic safely in the background
                        await memoryService.DistillIfNeededAsync(item.Id, stoppingToken);
                        touchedUsers.Add(item.UserId);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Failed to distill conversation {ConversationId}.", item.Id);
                    }
                }

                foreach (var userId in touchedUsers)
                {
                    try
                    {
                        await userMemory.RefreshAsync(userId, stoppingToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.LogWarning(ex, "Failed to refresh user memory for {UserId}.", userId);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Conversation distillation cycle failed.");
            }

            // Wait 15 seconds before checking the database again
            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
    }
}

