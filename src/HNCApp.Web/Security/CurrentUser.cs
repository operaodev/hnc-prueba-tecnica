using System.Security.Claims;
using HNCApp.Application.Abstractions;
using HNCApp.Application.Users.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace HNCApp.Web.Security;

public sealed class CurrentUser(
    AuthenticationStateProvider authenticationStateProvider,
    IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public async Task<CurrentUserInfo> GetAsync(CancellationToken cancellationToken = default)
    {
        var principal = httpContextAccessor.HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true)
        {
            var state = await authenticationStateProvider.GetAuthenticationStateAsync();
            principal = state.User;
        }

        if (principal.Identity?.IsAuthenticated != true)
        {
            return CurrentUserInfo.Anonymous;
        }

        var idValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idValue, out var id))
        {
            return CurrentUserInfo.Anonymous;
        }

        var roles = principal
            .FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToList();

        return new CurrentUserInfo(
            id,
            principal.FindFirstValue("full_name"),
            principal.FindFirstValue(ClaimTypes.Email),
            roles);
    }
}
