namespace HNCApp.Web.Security;

public static class PasswordGenerator
{
    /// <summary>
    /// Genera una contraseña aleatoria que cumple la política de Identity:
    /// mayúscula, minúscula, número y carácter especial.
    /// </summary>
    public static string Generate()
        => $"{Guid.NewGuid():N}Aa1!";
}
