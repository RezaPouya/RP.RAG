using RP.Rag.Domain.Entities.Products;

namespace RP.Rag.Domain.Entities.Shopping;

/// <summary>
/// A product saved by an authenticated user for later reference.
/// </summary>
public sealed class ProductBookmark
{
    public long Id { get; set; }

    /// <summary>
    /// Authenticated application user identifier.
    /// Must be obtained from the validated ClaimsPrincipal.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}


