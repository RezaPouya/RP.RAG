namespace RP.Rag.Domain.Entities.Shopping;

public sealed class ShoppingCart
{
    public Guid Id { get; set; }

    /// <summary>
    /// Authenticated application user identifier. Must come from the validated
    /// ClaimsPrincipal, never from an LLM tool argument or request body.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ShoppingCartItem> Items { get; set; } = new List<ShoppingCartItem>();
}


