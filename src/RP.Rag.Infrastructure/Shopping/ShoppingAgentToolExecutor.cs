using System.Security.Claims;
using System.Text.Json;
using RP.Rag.Application.Agents;
using RP.Rag.Application.Agents.Models;
using RP.Rag.Application.Shopping;

namespace RP.Rag.Infrastructure.Shopping;

/// <summary>Strict allow-list of shopping tools. Order and payment operations are intentionally not exposed.</summary>
public sealed class ShoppingAgentToolExecutor(IShoppingService shopping) : IAgentToolExecutor
{
    private static readonly JsonSerializerOptions ResultJsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly IReadOnlyList<AgentToolDefinition> Definitions =
    [
        new("get_cart", "Get the authenticated user's current shopping cart.", """{"type":"object","properties":{},"additionalProperties":false}"""),
        new("add_to_cart", "Add a quantity of an active, in-stock catalog product to the authenticated user's cart.", """{"type":"object","properties":{"productId":{"type":"integer","minimum":1},"quantity":{"type":"integer","minimum":1,"maximum":99}},"required":["productId","quantity"],"additionalProperties":false}"""),
        new("set_cart_quantity", "Set the quantity of a product already in the authenticated user's cart.", """{"type":"object","properties":{"productId":{"type":"integer","minimum":1},"quantity":{"type":"integer","minimum":1,"maximum":99}},"required":["productId","quantity"],"additionalProperties":false}"""),
        new("remove_from_cart", "Remove a product from the authenticated user's cart.", """{"type":"object","properties":{"productId":{"type":"integer","minimum":1}},"required":["productId"],"additionalProperties":false}"""),
        new("get_bookmarks", "Get the authenticated user's bookmarked active products.", """{"type":"object","properties":{},"additionalProperties":false}"""),
        new("bookmark_product", "Bookmark an active catalog product for the authenticated user.", """{"type":"object","properties":{"productId":{"type":"integer","minimum":1}},"required":["productId"],"additionalProperties":false}"""),
        new("remove_bookmark", "Remove a product from the authenticated user's bookmarks.", """{"type":"object","properties":{"productId":{"type":"integer","minimum":1}},"required":["productId"],"additionalProperties":false}""")
    ];

    public IReadOnlyList<AgentToolDefinition> GetDefinitions() => Definitions;

    public async Task<AgentToolResult> ExecuteAsync(
        ClaimsPrincipal principal,
        string toolName,
        string argumentsJson,
        CancellationToken cancellationToken = default)
    {
        if (principal.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value))
            return AgentToolResult.Failure("Authentication is required to use shopping tools.");

        using var document = JsonDocument.Parse(argumentsJson);
        var arguments = document.RootElement;
        if (arguments.ValueKind != JsonValueKind.Object)
            return AgentToolResult.Failure("Tool arguments must be a JSON object.");

        object result;
        switch (toolName)
        {
            case "get_cart":
                ValidateArguments(arguments);
                result = await shopping.GetCartAsync(principal, cancellationToken);
                break;
            case "add_to_cart":
                ValidateArguments(arguments, ["productId", "quantity"], ["productId", "quantity"]);
                result = await shopping.AddToCartAsync(principal, RequiredInt(arguments, "productId"), RequiredInt(arguments, "quantity"), cancellationToken);
                break;
            case "set_cart_quantity":
                ValidateArguments(arguments, ["productId", "quantity"], ["productId", "quantity"]);
                result = await shopping.SetQuantityAsync(principal, RequiredInt(arguments, "productId"), RequiredInt(arguments, "quantity"), cancellationToken);
                break;
            case "remove_from_cart":
                ValidateArguments(arguments, ["productId"], ["productId"]);
                result = await shopping.RemoveFromCartAsync(principal, RequiredInt(arguments, "productId"), cancellationToken);
                break;
            case "get_bookmarks":
                ValidateArguments(arguments);
                result = await shopping.GetBookmarksAsync(principal, cancellationToken);
                break;
            case "bookmark_product":
                ValidateArguments(arguments, ["productId"], ["productId"]);
                result = new { added = await shopping.AddBookmarkAsync(principal, RequiredInt(arguments, "productId"), cancellationToken) };
                break;
            case "remove_bookmark":
                ValidateArguments(arguments, ["productId"], ["productId"]);
                result = new { removed = await shopping.RemoveBookmarkAsync(principal, RequiredInt(arguments, "productId"), cancellationToken) };
                break;
            default:
                throw new InvalidOperationException($"Tool '{toolName}' is not registered.");
        }

        return AgentToolResult.Success(JsonSerializer.Serialize(result, ResultJsonOptions));
    }

    private static int RequiredInt(JsonElement arguments, string propertyName)
    {
        if (!arguments.TryGetProperty(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) || number <= 0)
            throw new ArgumentException($"A positive integer '{propertyName}' is required.");
        if (propertyName == "quantity" && number > 99)
            throw new ArgumentException("Quantity cannot exceed 99.");
        return number;
    }

    private static void ValidateArguments(
        JsonElement arguments,
        IReadOnlyCollection<string>? allowed = null,
        IReadOnlyCollection<string>? required = null)
    {
        allowed ??= Array.Empty<string>();
        required ??= Array.Empty<string>();
        foreach (var property in arguments.EnumerateObject())
        {
            if (!allowed.Contains(property.Name, StringComparer.Ordinal))
                throw new ArgumentException($"Unexpected argument '{property.Name}'.");
        }
        foreach (var propertyName in required)
        {
            if (!arguments.TryGetProperty(propertyName, out _))
                throw new ArgumentException($"Required argument '{propertyName}' is missing.");
        }
    }
}
