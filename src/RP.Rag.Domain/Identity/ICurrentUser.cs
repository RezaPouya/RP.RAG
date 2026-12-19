namespace RP.Rag.Domain.Identity;

/// <summary>
/// The authenticated user for the current request. Values are always resolved from the
/// server-side HTTP context (or the Blazor circuit's authentication state), never from
/// client input or model output.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Authenticated user identifier, or <c>null</c> when the request is anonymous.</summary>
    string? UserId { get; }

    /// <summary>Whether the current request carries an authenticated identity.</summary>
    bool IsAuthenticated { get; }

    /// <summary>Whether the authenticated user holds the Admin role.</summary>
    bool IsAdmin { get; }

    /// <summary>Returns the authenticated user identifier, or throws when there is no authenticated user.</summary>
    string RequireUserId();
}
