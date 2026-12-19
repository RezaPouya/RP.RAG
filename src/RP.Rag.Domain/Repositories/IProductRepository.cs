using Pgvector;
using RP.Rag.Domain.Entities.Products;

namespace RP.Rag.Domain.Repositories;

/// <summary>
/// Read and write access to the product catalog aggregate: products, chunks, documents,
/// tags, and indexing sync state.
/// </summary>
public interface IProductRepository
{
    Task<Product?> GetActiveAsync(int productId, CancellationToken ct = default);

    Task<IReadOnlyDictionary<int, Product>> GetWithDetailsAsync(
        IReadOnlyCollection<int> productIds, bool onlyActive = true, CancellationToken ct = default);

    Task<IReadOnlyDictionary<int, string>> GetNamesAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    Task<IReadOnlyDictionary<int, string>> GetCategoryNamesAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetAllTagNamesAsync(CancellationToken ct = default);

    Task<IReadOnlyDictionary<int, IReadOnlyCollection<string>>> GetTagsByProductAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    Task<IReadOnlyList<ProductTokenSource>> GetActiveTokenSourcesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ProductChunkMatch>> SearchSimilarChunksAsync(
        Vector queryVector, string modelName, int limit, bool onlyActive = true, CancellationToken ct = default);

    Task<IReadOnlyList<ProductChunkExcerpt>> GetLeadChunksAsync(
        IReadOnlyCollection<int> productIds, bool onlyActive = true, CancellationToken ct = default);

    Task<IReadOnlyList<ProductChunk>> GetChunksAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    Task<IReadOnlyList<Product>> GetAllWithSyncAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ProductSync>> GetPendingContentSyncAsync(
        int maxRetries, int take, CancellationToken ct = default);

    Task<IReadOnlyList<ProductSync>> GetPendingEmbeddingSyncAsync(
        int maxRetries, int take, CancellationToken ct = default);

    Task<IReadOnlyList<ProductSync>> GetSyncsAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    Task<IReadOnlyDictionary<int, Product>> GetWithDetailsForEmbeddingAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    Task<IReadOnlyList<int>> GetProductIdsWithoutSyncAsync(int take, CancellationToken ct = default);

    void AddSyncs(IEnumerable<ProductSync> syncs);

    Task ReplaceChunksAsync(
        IReadOnlyCollection<int> productIds, IReadOnlyList<ProductChunk> newChunks, CancellationToken ct = default);
}

/// <summary>A chunk returned by semantic similarity search, with its cosine distance.</summary>
public sealed record ProductChunkMatch(
    long ChunkId,
    int ProductId,
    string ChunkType,
    string? Header,
    string ChunkText,
    double Distance);

/// <summary>A lightweight chunk excerpt used for lexical-only lead-chunk fusion.</summary>
public sealed record ProductChunkExcerpt(
    long ChunkId,
    int ProductId,
    string ChunkType,
    string? Header,
    string ChunkText);

/// <summary>The product fields needed to build the category-token index.</summary>
public sealed record ProductTokenSource(
    string? CategoryName,
    string Name,
    string? Summary,
    string? Description,
    IReadOnlyList<string> Tags);
