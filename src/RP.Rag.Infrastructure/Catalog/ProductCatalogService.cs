using RP.Rag.Domain.Repositories;
using RP.RAG.Application.Catalog;

namespace RP.RAG.Infrastructure.Catalog;

public sealed class ProductCatalogService(IProductRepository products) : IProductCatalogService
{
    public async Task<IReadOnlyDictionary<int, ProductCard>> GetCardsAsync(IReadOnlyCollection<int> productIds,
        bool onlyActive = true, CancellationToken ct = default)
    {
        if (productIds.Count == 0)
            return new Dictionary<int, ProductCard>();

        var details = await products.GetWithDetailsAsync(productIds, onlyActive, ct);

        return details.Values.ToDictionary(
            p => p.Id,
            p => new ProductCard
            {
                ProductId = p.Id,
                Sku = p.SKU,
                Name = p.Name,
                Summary = p.Summary,
                CategoryName = p.Category?.Name ?? string.Empty,
                Tags = p.ProductTags.Select(pt => pt.Tag.Name).ToList(),
                Price = p.Price,
                StockCount = p.StockCount,
                IsActive = p.IsActive
            });
    }
}


