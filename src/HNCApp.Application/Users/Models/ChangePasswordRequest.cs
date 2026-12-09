namespace HNCApp.Application.Users.Models;

public sealed class ChangePasswordRequest
{
    /// <summary>
    /// Usuario objetivo. Si es null, se cambia la contraseña del usuario autenticado.
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Obligatoria solo cuando el usuario cambia su propia contraseña.
    /// </summary>
    public string? CurrentPassword { get; set; }

    public string NewPassword { get; set; } = string.Empty;
}
