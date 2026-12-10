namespace HNCApp.Application.Users;

/// <summary>
/// Política de contraseñas compartida por Identity y el generador de contraseñas.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;

    public const bool RequireDigit = true;

    public const bool RequireUppercase = true;

    public const bool RequireLowercase = true;

    public const bool RequireNonAlphanumeric = true;
}
