using RP.Rag.Application.Tracing.Models;

namespace RP.Rag.Application.Tracing;

public interface IAssistantTraceService
{
    Task<Guid> RecordAsync(AssistantTraceRecord record, CancellationToken cancellationToken = default);
    Task<AssistantTraceDetails?> GetAsync(string userId, Guid traceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssistantTraceSummary>> GetRecentAsync(
        string userId,
        Guid? conversationId = null,
        int take = 50,
        CancellationToken cancellationToken = default);
}
