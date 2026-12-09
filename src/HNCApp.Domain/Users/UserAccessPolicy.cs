namespace HNCApp.Domain.Users;

/// <summary>
/// Define las políticas de acceso relacionadas con la gestión de usuarios.
/// </summary>
public static class UserAccessPolicy
{
    /// <summary>
    /// Verifica que el usuario tenga el rol <see cref="UserRoles.Administrator"/>.
    /// </summary>
    /// <param name="roles">Roles del usuario que intenta realizar la operación.</param>
    /// <exception cref="UserPolicyException">
    /// Se lanza cuando el usuario no tiene el rol Administrador.
    /// </exception>
    public static void EnsureCanManageUsers(IEnumerable<string> roles)
    {
        var isAdministrator = roles.Contains(UserRoles.Administrator, StringComparer.Ordinal);

        if (!isAdministrator)
        {
            throw new UserPolicyException("Solo un usuario con rol Administrador puede gestionar usuarios.");
        }
    }
}
