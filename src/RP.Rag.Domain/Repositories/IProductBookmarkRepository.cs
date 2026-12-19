using RP.Rag.Domain.Entities.Products;
using RP.Rag.Domain.Entities.Shopping;

namespace RP.Rag.Domain.Repositories;

/// <summary>Read and write access to a user's product bookmarks.</summary>
public interface IProductBookmarkRepository
{
    Task<IReadOnlyList<Product>> GetBookmarkedProductsAsync(string userId, CancellationToken ct = default);

    Task<bool> ExistsAsync(string userId, int productId, CancellationToken ct = default);

    ProductBookmark Add(string userId, int productId);

    Task<ProductBookmark?> GetAsync(string userId, int productId, CancellationToken ct = default);

    void Remove(ProductBookmark bookmark);
}
