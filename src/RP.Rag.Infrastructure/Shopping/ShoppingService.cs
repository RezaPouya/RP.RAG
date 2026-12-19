using RP.Rag.Application.Shopping;
using RP.Rag.Application.Shopping.Models;
using RP.Rag.Domain.Entities.Products;
using RP.Rag.Domain.Entities.Shopping;
using RP.Rag.Domain.Identity;
using RP.Rag.Domain.Repositories;
using RP.Rag.Infrastructure.Data;
using RP.RAG.Application.Catalog;

namespace RP.Rag.Infrastructure.Shopping;

public sealed class ShoppingService(
    ICurrentUser currentUser,
    IShoppingCartRepository carts,
    IProductBookmarkRepository bookmarks,
    IProductRepository products,
    IUnitOfWork unitOfWork) : IShoppingService
{
    public async Task<ShoppingCartDto> GetCartAsync(CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();
        var cart = await carts.GetByUserAsync(userId, ct);
        return cart is null ? new ShoppingCartDto(Guid.Empty, [], 0m, 0) : Map(cart);
    }

    public async Task<ShoppingCartDto> AddToCartAsync(int productId, int quantity = 1, CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();
        ValidateQuantity(quantity);

        var product = await products.GetActiveAsync(productId, ct)
            ?? throw new KeyNotFoundException("Product was not found or is no longer available.");
        if (product.StockCount < quantity)
            throw new InvalidOperationException("Requested quantity exceeds available stock.");

        var cart = await carts.GetByUserAsync(userId, ct) ?? carts.Create(userId);

        var item = cart.Items.SingleOrDefault(x => x.ProductId == productId);
        var newQuantity = (item?.Quantity ?? 0) + quantity;
        if (newQuantity > product.StockCount)
            throw new InvalidOperationException("Total cart quantity exceeds available stock.");

        if (item is null)
        {
            cart.Items.Add(new ShoppingCartItem { ProductId = product.Id, Quantity = quantity, UnitPrice = product.Price });
        }
        else
        {
            item.Quantity = newQuantity;
            item.UnitPrice = product.Price;
            item.UpdatedAt = DateTime.UtcNow;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
        return await GetCartAsync(ct);
    }

    public async Task<ShoppingCartDto> SetQuantityAsync(int productId, int quantity, CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();
        ValidateQuantity(quantity);

        var item = await carts.GetItemAsync(userId, productId, ct)
            ?? throw new KeyNotFoundException("Cart item was not found.");
        if (!item.Product.IsActive)
            throw new InvalidOperationException("Product is no longer available.");
        if (quantity > item.Product.StockCount)
            throw new InvalidOperationException("Requested quantity exceeds available stock.");

        item.Quantity = quantity;
        item.UnitPrice = item.Product.Price;
        item.UpdatedAt = item.ShoppingCart.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
        return await GetCartAsync(ct);
    }

    public async Task<ShoppingCartDto> RemoveFromCartAsync(int productId, CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();

        var item = await carts.GetItemAsync(userId, productId, ct);
        if (item is not null)
        {
            item.ShoppingCart.UpdatedAt = DateTime.UtcNow;
            carts.RemoveItem(item);
            await unitOfWork.SaveChangesAsync(ct);
        }

        return await GetCartAsync(ct);
    }

    public async Task<IReadOnlyList<ProductCard>> GetBookmarksAsync(CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();
        var bookmarked = await bookmarks.GetBookmarkedProductsAsync(userId, ct);
        return bookmarked.Select(ToCard).ToList();
    }

    public async Task<bool> AddBookmarkAsync(int productId, CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();

        if (await products.GetActiveAsync(productId, ct) is null)
            throw new KeyNotFoundException("Product was not found or is no longer available.");
        if (await bookmarks.ExistsAsync(userId, productId, ct))
            return false;

        bookmarks.Add(userId, productId);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RemoveBookmarkAsync(int productId, CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();

        var bookmark = await bookmarks.GetAsync(userId, productId, ct);
        if (bookmark is null)
            return false;

        bookmarks.Remove(bookmark);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    public Task<bool> IsBookmarkedAsync(int productId, CancellationToken ct = default) =>
        bookmarks.ExistsAsync(currentUser.RequireUserId(), productId, ct);

    private static void ValidateQuantity(int quantity)
    {
        if (quantity is < 1 or > 99)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be between 1 and 99.");
    }

    private static ProductCard ToCard(Product product) => new()
    {
        ProductId = product.Id,
        Sku = product.SKU,
        Name = product.Name,
        Summary = product.Summary,
        CategoryName = product.Category?.Name ?? string.Empty,
        Tags = product.ProductTags.Select(pt => pt.Tag.Name).ToList(),
        Price = product.Price,
        StockCount = product.StockCount,
        IsActive = product.IsActive
    };

    private static ShoppingCartDto Map(ShoppingCart cart)
    {
        var items = cart.Items.Select(x => new ShoppingCartItemDto(
            x.ProductId,
            x.Product.SKU,
            x.Product.Name,
            x.Product.Summary,
            x.Product.Price,
            x.UnitPrice,
            x.UnitPrice != x.Product.Price,
            x.Quantity,
            x.Product.StockCount,
            x.Product.Price * x.Quantity)).ToList();

        return new ShoppingCartDto(cart.Id, items, items.Sum(x => x.LineTotal), items.Sum(x => x.Quantity));
    }
}
