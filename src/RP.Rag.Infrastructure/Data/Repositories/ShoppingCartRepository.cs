using Microsoft.EntityFrameworkCore;
using RP.Rag.Domain.Entities.Shopping;
using RP.Rag.Domain.Repositories;

namespace RP.Rag.Infrastructure.Data.Repositories;

public sealed class ShoppingCartRepository(RpRagDbContext db) : IShoppingCartRepository
{
    public Task<ShoppingCart?> GetByUserAsync(string userId, CancellationToken ct = default) =>
        db.ShoppingCarts
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .SingleOrDefaultAsync(x => x.UserId == userId, ct);

    public ShoppingCart Create(string userId)
    {
        var cart = new ShoppingCart { Id = Guid.NewGuid(), UserId = userId };
        db.ShoppingCarts.Add(cart);
        return cart;
    }

    public Task<ShoppingCartItem?> GetItemAsync(string userId, int productId, CancellationToken ct = default) =>
        db.ShoppingCartItems
            .Include(x => x.ShoppingCart)
            .Include(x => x.Product)
            .SingleOrDefaultAsync(x => x.ProductId == productId && x.ShoppingCart.UserId == userId, ct);

    public void RemoveItem(ShoppingCartItem item) => db.ShoppingCartItems.Remove(item);
}
