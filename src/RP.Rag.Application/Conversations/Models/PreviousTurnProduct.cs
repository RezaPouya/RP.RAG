using RP.RAG.Application.Catalog;

namespace RP.Rag.Application.Conversations.Models;

/// <summary>
/// A product cited by an earlier assistant answer, kept with its original reference number
/// so follow-up turns can resolve phrases like "all of these" to real catalog product IDs.
/// </summary>
public sealed record PreviousTurnProduct(
    int RefNumber,
    int ProductId,
    ProductCard? Card);
