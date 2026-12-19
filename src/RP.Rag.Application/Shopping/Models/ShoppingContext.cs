using RP.RAG.Application.Catalog;

namespace RP.Rag.Application.Shopping.Models;

/// <summary>Application-fetched cart and bookmark state for the authenticated user.</summary>
public sealed record ShoppingContext(
    ShoppingCartDto Cart,
    IReadOnlyList<ProductCard> Bookmarks);
