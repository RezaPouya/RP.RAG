using RP.Rag.Domain.Entities.Shopping;

namespace RP.Rag.Domain.Repositories;

/// <summary>Read and write access to a user's shopping cart and its items.</summary>
public interface IShoppingCartRepository
{
    Task<ShoppingCart?> GetByUserAsync(string userId, CancellationToken ct = default);

    ShoppingCart Create(string userId);

    Task<ShoppingCartItem?> GetItemAsync(string userId, int productId, CancellationToken ct = default);

    void RemoveItem(ShoppingCartItem item);
}
