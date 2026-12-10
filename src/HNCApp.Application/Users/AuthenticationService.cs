using HNCApp.Application.Abstractions;
using HNCApp.Application.Users.Models;

namespace HNCApp.Application.Users;

/// <summary>
/// Reglas de autenticación que no dependen del mecanismo de cookie de la Web.
/// </summary>
public sealed class AuthenticationService(IUserAccountStore userAccountStore)
{
    public async Task<UserAccount?> FindActiveByEmailAsync(
        string? email,
        CancellationToken cancellationToken = default)
    {
        var userName = email?.Trim();

        if (string.IsNullOrWhiteSpace(userName))
        {
            return null;
        }

        var account = await userAccountStore.FindByUserNameAsync(userName, cancellationToken);

        return account is { IsActive: true } ? account : null;
    }
}
