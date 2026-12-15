using RP.Rag.Domain.Entities.Products;

namespace RP.Rag.Domain.Entities.Shopping;

public sealed class ShoppingCartItem
{
    public long Id { get; set; }

    public Guid ShoppingCartId { get; set; }
    public ShoppingCart ShoppingCart { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }

    /// <summary>
    /// Product price observed when the item was last added/updated.
    /// It is a display/change-detection snapshot, not the authoritative price
    /// for a future order. Revalidate Product.Price at checkout.
    /// </summary>
    public decimal UnitPrice { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}


