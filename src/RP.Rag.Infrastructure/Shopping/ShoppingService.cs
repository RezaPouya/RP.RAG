using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RP.Rag.Domain.Entities.Shopping;
using RP.Rag.Infrastructure.Data;
using RP.Rag.Application.Shopping;
using RP.Rag.Application.Shopping.Models;
using RP.RAG.Application.Catalog;

namespace RP.Rag.Infrastructure.Shopping;

public sealed class ShoppingService(RpRagDbContext db) : IShoppingService
{
    private static string GetUserId(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("Authentication is required.");
        var id = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return string.IsNullOrWhiteSpace(id) ? throw new UnauthorizedAccessException("Authenticated user id is missing.") : id;
    }

    public async Task<ShoppingCartDto> GetCartAsync(ClaimsPrincipal principal, CancellationToken ct = default)
    {
        var userId = GetUserId(principal);
        var cart = await db.ShoppingCarts.AsNoTracking()
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (cart is null) return new ShoppingCartDto(Guid.Empty, [], 0m, 0);
        return Map(cart);
    }

    public async Task<ShoppingCartDto> AddToCartAsync(ClaimsPrincipal principal, int productId, int quantity = 1, CancellationToken ct = default)
    {
        var userId = GetUserId(principal);
        ValidateQuantity(quantity);
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == productId && p.IsActive, ct)
            ?? throw new KeyNotFoundException("Product was not found or is no longer available.");
        if (product.StockCount < quantity) throw new InvalidOperationException("Requested quantity exceeds available stock.");

        var cart = await db.ShoppingCarts.Include(x => x.Items).SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (cart is null)
        {
            cart = new ShoppingCart { Id = Guid.NewGuid(), UserId = userId };
            db.ShoppingCarts.Add(cart);
        }

        var item = cart.Items.SingleOrDefault(x => x.ProductId == productId);
        var newQuantity = (item?.Quantity ?? 0) + quantity;
        if (newQuantity > product.StockCount) throw new InvalidOperationException("Total cart quantity exceeds available stock.");
        if (item is null)
            cart.Items.Add(new ShoppingCartItem { ProductId = product.Id, Quantity = quantity, UnitPrice = product.Price });
        else
        {
            item.Quantity = newQuantity;
            item.UnitPrice = product.Price;
            item.UpdatedAt = DateTime.UtcNow;
        }
        cart.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return await GetCartAsync(principal, ct);
    }

    public async Task<ShoppingCartDto> SetQuantityAsync(ClaimsPrincipal principal, int productId, int quantity, CancellationToken ct = default)
    {
        var userId = GetUserId(principal);
        ValidateQuantity(quantity);
        var item = await db.ShoppingCartItems.Include(x => x.ShoppingCart).Include(x => x.Product)
            .SingleOrDefaultAsync(x => x.ProductId == productId && x.ShoppingCart.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Cart item was not found.");
        if (!item.Product.IsActive) throw new InvalidOperationException("Product is no longer available.");
        if (quantity > item.Product.StockCount) throw new InvalidOperationException("Requested quantity exceeds available stock.");
        item.Quantity = quantity;
        item.UnitPrice = item.Product.Price;
        item.UpdatedAt = item.ShoppingCart.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return await GetCartAsync(principal, ct);
    }

    public async Task<ShoppingCartDto> RemoveFromCartAsync(ClaimsPrincipal principal, int productId, CancellationToken ct = default)
    {
        var userId = GetUserId(principal);
        var item = await db.ShoppingCartItems.Include(x => x.ShoppingCart)
            .SingleOrDefaultAsync(x => x.ProductId == productId && x.ShoppingCart.UserId == userId, ct);
        if (item is not null)
        {
            item.ShoppingCart.UpdatedAt = DateTime.UtcNow;
            db.ShoppingCartItems.Remove(item);
            await db.SaveChangesAsync(ct);
        }
        return await GetCartAsync(principal, ct);
    }

    public async Task<IReadOnlyList<ProductCard>> GetBookmarksAsync(ClaimsPrincipal principal, CancellationToken ct = default)
    {
        var userId = GetUserId(principal);
        return await db.ProductBookmarks.AsNoTracking().Where(x => x.UserId == userId && x.Product.IsActive)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new ProductCard { ProductId = x.Product.Id, Sku = x.Product.SKU, Name = x.Product.Name,
                Summary = x.Product.Summary, CategoryName = x.Product.Category.Name,
                Tags = x.Product.ProductTags.Select(t => t.Tag.Name).ToList(), Price = x.Product.Price,
                StockCount = x.Product.StockCount, IsActive = x.Product.IsActive })
            .ToListAsync(ct);
    }

    public async Task<bool> AddBookmarkAsync(ClaimsPrincipal principal, int productId, CancellationToken ct = default)
    {
        var userId = GetUserId(principal);
        var exists = await db.Products.AnyAsync(p => p.Id == productId && p.IsActive, ct);
        if (!exists) throw new KeyNotFoundException("Product was not found or is no longer available.");
        if (await db.ProductBookmarks.AnyAsync(x => x.UserId == userId && x.ProductId == productId, ct)) return false;
        db.ProductBookmarks.Add(new ProductBookmark { UserId = userId, ProductId = productId });
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RemoveBookmarkAsync(ClaimsPrincipal principal, int productId, CancellationToken ct = default)
    {
        var userId = GetUserId(principal);
        var bookmark = await db.ProductBookmarks.SingleOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId, ct);
        if (bookmark is null) return false;
        db.ProductBookmarks.Remove(bookmark);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public Task<bool> IsBookmarkedAsync(ClaimsPrincipal principal, int productId, CancellationToken ct = default)
    {
        var userId = GetUserId(principal);
        return db.ProductBookmarks.AnyAsync(x => x.UserId == userId && x.ProductId == productId, ct);
    }

    private static void ValidateQuantity(int quantity)
    {
        if (quantity is < 1 or > 99) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be between 1 and 99.");
    }

    private static ShoppingCartDto Map(ShoppingCart cart)
    {
        var items = cart.Items.Select(x => new ShoppingCartItemDto(x.ProductId, x.Product.SKU, x.Product.Name,
            x.Product.Summary, x.Product.Price, x.UnitPrice, x.UnitPrice != x.Product.Price, x.Quantity, x.Product.StockCount, x.Product.Price * x.Quantity)).ToList();
        return new ShoppingCartDto(cart.Id, items, items.Sum(x => x.LineTotal), items.Sum(x => x.Quantity));
    }
}
