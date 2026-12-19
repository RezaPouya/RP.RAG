using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using RP.Rag.Domain.Entities.Products;
using RP.Rag.Domain.Repositories;

namespace RP.Rag.Infrastructure.Data.Repositories;

public sealed class ProductRepository(RpRagDbContext db) : IProductRepository
{
    private static readonly string[] LeadChunkTypes = ["summary", "description"];

    public Task<Product?> GetActiveAsync(int productId, CancellationToken ct = default) =>
        db.Products.SingleOrDefaultAsync(p => p.Id == productId && p.IsActive, ct);

    public async Task<IReadOnlyDictionary<int, Product>> GetWithDetailsAsync(
        IReadOnlyCollection<int> productIds, bool onlyActive = true, CancellationToken ct = default)
    {
        if (productIds.Count == 0)
            return new Dictionary<int, Product>();

        var ids = productIds.ToList();

        return await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.ProductTags)
                .ThenInclude(pt => pt.Tag)
            .Where(p => ids.Contains(p.Id))
            .Where(p => !onlyActive || p.IsActive)
            .ToDictionaryAsync(p => p.Id, ct);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetNamesAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default)
    {
        if (productIds.Count == 0)
            return new Dictionary<int, string>();

        var ids = productIds.ToList();

        return await db.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Name })
            .ToDictionaryAsync(p => p.Id, p => p.Name, ct);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetCategoryNamesAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default)
    {
        if (productIds.Count == 0)
            return new Dictionary<int, string>();

        var ids = productIds.ToList();

        return await db.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, CategoryName = p.Category != null ? p.Category.Name : string.Empty })
            .ToDictionaryAsync(p => p.Id, p => p.CategoryName, ct);
    }

    public async Task<IReadOnlyList<string>> GetAllTagNamesAsync(CancellationToken ct = default) =>
        await db.Tags.AsNoTracking().Select(t => t.Name).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<int, IReadOnlyCollection<string>>> GetTagsByProductAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default)
    {
        if (productIds.Count == 0)
            return new Dictionary<int, IReadOnlyCollection<string>>();

        var ids = productIds.ToList();

        var rows = await db.ProductTags
            .AsNoTracking()
            .Where(pt => ids.Contains(pt.ProductId))
            .Select(pt => new { pt.ProductId, TagName = pt.Tag.Name })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.ProductId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyCollection<string>)g.Select(x => x.TagName).ToHashSet(StringComparer.OrdinalIgnoreCase));
    }

    public async Task<IReadOnlyList<ProductTokenSource>> GetActiveTokenSourcesAsync(CancellationToken ct = default)
    {
        var rows = await db.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Select(p => new
            {
                CategoryName = p.Category != null ? p.Category.Name : null,
                p.Name,
                p.Summary,
                p.Description,
                Tags = p.ProductTags.Select(pt => pt.Tag.Name).ToList()
            })
            .ToListAsync(ct);

        return rows
            .Select(r => new ProductTokenSource(r.CategoryName, r.Name, r.Summary, r.Description, r.Tags))
            .ToList();
    }

    public async Task<IReadOnlyList<ProductChunkMatch>> SearchSimilarChunksAsync(
        Vector queryVector, string modelName, int limit, bool onlyActive = true, CancellationToken ct = default)
    {
        var rows = await db.ProductChunks
            .AsNoTracking()
            .Where(c => !onlyActive || c.IsActive)
            .Where(c => c.Embedding != null && c.EmbeddingModel == modelName)
            .Select(c => new
            {
                c.Id,
                c.ProductId,
                c.ChunkType,
                c.Header,
                c.ChunkText,
                Distance = c.Embedding!.CosineDistance(queryVector)
            })
            .OrderBy(x => x.Distance)
            .Take(limit)
            .ToListAsync(ct);

        return rows
            .Select(r => new ProductChunkMatch(r.Id, r.ProductId, r.ChunkType, r.Header, r.ChunkText, r.Distance))
            .ToList();
    }

    public async Task<IReadOnlyList<ProductChunkExcerpt>> GetLeadChunksAsync(
        IReadOnlyCollection<int> productIds, bool onlyActive = true, CancellationToken ct = default)
    {
        if (productIds.Count == 0)
            return [];

        var ids = productIds.ToList();

        var rows = await db.ProductChunks
            .AsNoTracking()
            .Where(c => ids.Contains(c.ProductId))
            .Where(c => !onlyActive || c.IsActive)
            .Where(c => c.Ordinal == 0 && LeadChunkTypes.Contains(c.ChunkType))
            .Select(c => new { c.Id, c.ProductId, c.ChunkType, c.Header, c.ChunkText })
            .ToListAsync(ct);

        return rows
            .Select(r => new ProductChunkExcerpt(r.Id, r.ProductId, r.ChunkType, r.Header, r.ChunkText))
            .ToList();
    }

    public async Task<IReadOnlyList<ProductChunk>> GetChunksAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default)
    {
        if (productIds.Count == 0)
            return [];

        var ids = productIds.ToList();
        return await db.ProductChunks.Where(c => ids.Contains(c.ProductId)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Product>> GetAllWithSyncAsync(CancellationToken ct = default) =>
        await db.Products.Include(p => p.Sync).ToListAsync(ct);

    public async Task<IReadOnlyList<ProductSync>> GetPendingContentSyncAsync(
        int maxRetries, int take, CancellationToken ct = default) =>
        await db.ProductSyncs
            .Include(s => s.Product)
                .ThenInclude(p => p.Category)
            .Include(s => s.Product)
                .ThenInclude(p => p.ProductTags)
                    .ThenInclude(pt => pt.Tag)
            .Include(s => s.Product)
                .ThenInclude(p => p.Documents)
            .Where(s => s.Product.IsActive && s.ContentChanged && s.ContentSyncRetries < maxRetries)
            .OrderBy(s => s.ProductId)
            .Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductSync>> GetPendingEmbeddingSyncAsync(
        int maxRetries, int take, CancellationToken ct = default) =>
        await db.ProductSyncs
            .Where(s => s.EmbeddingChanged && s.EmbeddingSyncRetries < maxRetries)
            .OrderBy(s => s.UpdatedAt)
            .Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductSync>> GetSyncsAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default)
    {
        if (productIds.Count == 0)
            return [];

        var ids = productIds.ToList();
        return await db.ProductSyncs.Where(s => ids.Contains(s.ProductId)).ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<int, Product>> GetWithDetailsForEmbeddingAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default)
    {
        if (productIds.Count == 0)
            return new Dictionary<int, Product>();

        var ids = productIds.ToList();

        return await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.ProductTags)
                .ThenInclude(pt => pt.Tag)
            .Include(p => p.Documents)
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);
    }

    public async Task<IReadOnlyList<int>> GetProductIdsWithoutSyncAsync(int take, CancellationToken ct = default)
    {
        var synced = await db.ProductSyncs.AsNoTracking().Select(p => p.ProductId).ToListAsync(ct);

        return await db.Products
            .AsNoTracking()
            .Where(p => !synced.Contains(p.Id))
            .OrderBy(p => p.Id)
            .Select(p => p.Id)
            .Take(take)
            .ToListAsync(ct);
    }

    public void AddSyncs(IEnumerable<ProductSync> syncs) => db.ProductSyncs.AddRange(syncs);

    public async Task ReplaceChunksAsync(
        IReadOnlyCollection<int> productIds, IReadOnlyList<ProductChunk> newChunks, CancellationToken ct = default)
    {
        var ids = productIds.ToList();

        var oldChunks = await db.ProductChunks.Where(c => ids.Contains(c.ProductId)).ToListAsync(ct);
        db.ProductChunks.RemoveRange(oldChunks);

        foreach (var chunk in newChunks)
        {
            chunk.Id = 0;
            db.ProductChunks.Add(chunk);
        }
    }
}
