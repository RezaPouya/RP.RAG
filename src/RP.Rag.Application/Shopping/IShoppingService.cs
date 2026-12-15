using System.Security.Claims;
using RP.Rag.Application.Shopping.Models;

namespace RP.Rag.Application.Shopping;

/// <summary>Shopping operations scoped to the authenticated principal. Never accept a user id from a client or an LLM.</summary>
public interface IShoppingService
{
    Task<ShoppingCartDto> GetCartAsync(ClaimsPrincipal principal, CancellationToken ct = default);
    Task<ShoppingCartDto> AddToCartAsync(ClaimsPrincipal principal, int productId, int quantity = 1, CancellationToken ct = default);
    Task<ShoppingCartDto> SetQuantityAsync(ClaimsPrincipal principal, int productId, int quantity, CancellationToken ct = default);
    Task<ShoppingCartDto> RemoveFromCartAsync(ClaimsPrincipal principal, int productId, CancellationToken ct = default);
    Task<IReadOnlyList<RP.RAG.Application.Catalog.ProductCard>> GetBookmarksAsync(ClaimsPrincipal principal, CancellationToken ct = default);
    Task<bool> AddBookmarkAsync(ClaimsPrincipal principal, int productId, CancellationToken ct = default);
    Task<bool> RemoveBookmarkAsync(ClaimsPrincipal principal, int productId, CancellationToken ct = default);
    Task<bool> IsBookmarkedAsync(ClaimsPrincipal principal, int productId, CancellationToken ct = default);
}
