using System.Security.Claims;
using RP.Rag.Application.Ask.Models;

namespace RP.RAG.Application.Ask;

public interface IAskService
{
    Task<AskResponse> AskAsync(
        ClaimsPrincipal user,
        string question,
        int? topProducts = null,
        Guid? conversationId = null,
        CancellationToken ct = default);
}
