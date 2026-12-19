using Microsoft.EntityFrameworkCore;
using RP.Rag.Domain.Entities.Products;
using RP.Rag.Domain.Entities.Shopping;
using RP.Rag.Domain.Repositories;

namespace RP.Rag.Infrastructure.Data.Repositories;

public sealed class ProductBookmarkRepository(RpRagDbContext db) : IProductBookmarkRepository
{
    public async Task<IReadOnlyList<Product>> GetBookmarkedProductsAsync(
        string userId, CancellationToken ct = default)
    {
        var productIds = await db.ProductBookmarks.AsNoTracking()
            .Where(x => x.UserId == userId && x.Product.IsActive)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => x.ProductId)
            .ToListAsync(ct);

        if (productIds.Count == 0)
            return [];

        var products = await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.ProductTags)
                .ThenInclude(pt => pt.Tag)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        return productIds
            .Where(products.ContainsKey)
            .Select(id => products[id])
            .ToList();
    }

    public Task<bool> ExistsAsync(string userId, int productId, CancellationToken ct = default) =>
        db.ProductBookmarks.AnyAsync(x => x.UserId == userId && x.ProductId == productId, ct);

    public ProductBookmark Add(string userId, int productId)
    {
        var bookmark = new ProductBookmark { UserId = userId, ProductId = productId };
        db.ProductBookmarks.Add(bookmark);
        return bookmark;
    }

    public Task<ProductBookmark?> GetAsync(string userId, int productId, CancellationToken ct = default) =>
        db.ProductBookmarks.SingleOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId, ct);

    public void Remove(ProductBookmark bookmark) => db.ProductBookmarks.Remove(bookmark);
}
