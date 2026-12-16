using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace RP.Rag.Web.Services;

// Custom provider name avoids a clash with the framework's revalidating provider.
public sealed class CustomAuthenticationStateProvider : RevalidatingServerAuthenticationStateProvider
{
    public CustomAuthenticationStateProvider(ILoggerFactory loggerFactory)
        : base(loggerFactory)
    {
    }

    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(30);

    protected override Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        // Simple check: is the user still authenticated?
        return Task.FromResult(authenticationState?.User?.Identity?.IsAuthenticated ?? false);
    }
}

