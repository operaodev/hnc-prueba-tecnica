namespace HNCApp.Application.Users;

public static class PasswordGenerator
{
    /// <summary>
    /// Genera una contraseña aleatoria que cumple <see cref="PasswordPolicy"/>:
    /// mayúscula, minúscula, número y carácter especial.
    /// </summary>
    public static string Generate()
        => $"{Guid.NewGuid():N}Aa1!";
}
