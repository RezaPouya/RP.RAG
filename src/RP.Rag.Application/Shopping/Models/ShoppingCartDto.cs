namespace RP.Rag.Application.Shopping.Models;

public sealed record ShoppingCartDto(Guid CartId, IReadOnlyList<ShoppingCartItemDto> Items, decimal Total, int TotalQuantity);
public sealed record ShoppingCartItemDto(int ProductId, string Sku, string Name, string? Summary, decimal UnitPrice, decimal AddedUnitPrice, bool PriceChanged, int Quantity, int StockCount, decimal LineTotal);
