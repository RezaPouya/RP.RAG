using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using RP.Rag.Domain.Identity;

namespace RP.Rag.Web.Services;

/// <summary>
/// Resolves the authenticated user from the server-side HTTP context. During a Blazor Server
/// interactive circuit the HTTP context is no longer available, so the circuit's authentication
/// state (captured from the HTTP context when the circuit connected) is used as the fallback.
/// Identity is never taken from client input or model output.
/// </summary>
public sealed class CurrentUser(
    IHttpContextAccessor httpContextAccessor,
    AuthenticationStateProvider authenticationStateProvider) : ICurrentUser
{
    public string? UserId => Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public bool IsAdmin => Principal?.IsInRole("Admin") == true;

    public string RequireUserId() =>
        string.IsNullOrWhiteSpace(UserId)
            ? throw new UnauthorizedAccessException("Authentication is required.")
            : UserId;

    private ClaimsPrincipal? Principal
    {
        get
        {
            var httpUser = httpContextAccessor.HttpContext?.User;
            if (httpUser?.Identity?.IsAuthenticated == true)
                return httpUser;

            try
            {
                var state = authenticationStateProvider.GetAuthenticationStateAsync();
                if (state.IsCompletedSuccessfully)
                    return state.Result.User;
            }
            catch (InvalidOperationException)
            {
                // The circuit authentication state is not available yet.
            }

            return null;
        }
    }
}
