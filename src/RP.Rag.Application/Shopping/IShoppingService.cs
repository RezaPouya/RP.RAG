using RP.Rag.Application.Shopping.Models;

namespace RP.Rag.Application.Shopping;

/// <summary>
/// Shopping operations scoped to the authenticated user resolved by <c>ICurrentUser</c>.
/// Never accept a user id from a client or an LLM.
/// </summary>
public interface IShoppingService
{
    Task<ShoppingCartDto> GetCartAsync(CancellationToken ct = default);
    Task<ShoppingCartDto> AddToCartAsync(int productId, int quantity = 1, CancellationToken ct = default);
    Task<ShoppingCartDto> SetQuantityAsync(int productId, int quantity, CancellationToken ct = default);
    Task<ShoppingCartDto> RemoveFromCartAsync(int productId, CancellationToken ct = default);
    Task<IReadOnlyList<RP.RAG.Application.Catalog.ProductCard>> GetBookmarksAsync(CancellationToken ct = default);
    Task<bool> AddBookmarkAsync(int productId, CancellationToken ct = default);
    Task<bool> RemoveBookmarkAsync(int productId, CancellationToken ct = default);
    Task<bool> IsBookmarkedAsync(int productId, CancellationToken ct = default);
}
