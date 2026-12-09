namespace HNCApp.Domain.Users;

/// <summary>
/// Catálogo de roles disponibles en el sistema.
/// </summary>
public static class UserRoles
{
    /// <summary>
    /// Gestiona usuarios y configuración del sistema.
    /// </summary>
    public const string Administrator = "Administrador";

    /// <summary>
    /// Puede crear y eliminar recursos de negocio.
    /// </summary>
    public const string Supervisor = "Supervisor";

    /// <summary>
    /// Acceso básico de solo lectura.
    /// </summary>
    public const string Employee = "Empleado";

    /// <summary>
    /// Todos los roles válidos del sistema.
    /// </summary>
    public static readonly IReadOnlyList<string> All =
    [
        Administrator,
        Supervisor,
        Employee
    ];

    /// <summary>
    /// Indica si el rol indicado existe en el catálogo.
    /// </summary>
    public static bool IsValid(string? role)
        => !string.IsNullOrWhiteSpace(role)
           && All.Contains(role, StringComparer.Ordinal);
}
