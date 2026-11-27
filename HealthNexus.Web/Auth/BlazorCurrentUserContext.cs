using System.Security.Claims;
using HealthNexus.ApplicationLayer.Auth.Abstractions;
using Microsoft.AspNetCore.Components.Authorization;

namespace HealthNexus.Auth;

public sealed class BlazorCurrentUserContext : ICurrentUserContext
{
    private readonly AuthenticationStateProvider _authenticationStateProvider;

    public BlazorCurrentUserContext(AuthenticationStateProvider authenticationStateProvider)
    {
        _authenticationStateProvider = authenticationStateProvider;
    }

    public async Task<CurrentUser> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var authenticationState = await _authenticationStateProvider.GetAuthenticationStateAsync();
        var principal = authenticationState.User;
        var userIdClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = int.TryParse(userIdClaim, out var parsedUserId) ? parsedUserId : null;

        return new CurrentUser(userId, principal.FindFirstValue(ClaimTypes.Role));
    }
}
