using HNCApp.Domain.Users;

namespace HNCApp.Domain.Contacts;

public static class ContactAccessPolicy
{
    public static bool CanView(IEnumerable<string> roles)
        => roles.Any(HasKnownRole);

    public static bool CanCreate(IEnumerable<string> roles, ContactType type)
        => IsManager(roles) || (IsEmployee(roles) && type == ContactType.Client);

    public static bool CanEdit(IEnumerable<string> roles, ContactType currentType, ContactType requestedType)
        => IsManager(roles)
           || (IsEmployee(roles) && currentType == ContactType.Client && requestedType == ContactType.Client);

    public static bool CanDelete(IEnumerable<string> roles, ContactType type)
        => IsManager(roles) || (IsEmployee(roles) && type == ContactType.Client);

    public static bool CanChangeType(IEnumerable<string> roles)
        => IsManager(roles);

    public static void EnsureCanView(IEnumerable<string> roles)
    {
        if (!CanView(roles))
        {
            throw new ContactPolicyException("No tenés permiso para ver contactos.");
        }
    }

    public static void EnsureCanCreate(IEnumerable<string> roles, ContactType type)
    {
        if (!CanCreate(roles, type))
        {
            throw new ContactPolicyException("No tenés permiso para crear este tipo de contacto.");
        }
    }

    public static void EnsureCanEdit(
        IEnumerable<string> roles,
        ContactType currentType,
        ContactType requestedType)
    {
        if (!CanEdit(roles, currentType, requestedType))
        {
            throw new ContactPolicyException("No tenés permiso para editar este contacto.");
        }
    }

    public static void EnsureCanDelete(IEnumerable<string> roles, ContactType type)
    {
        if (!CanDelete(roles, type))
        {
            throw new ContactPolicyException("No tenés permiso para eliminar este contacto.");
        }
    }

    public static void EnsureCanChangeType(IEnumerable<string> roles)
    {
        if (!CanChangeType(roles))
        {
            throw new ContactPolicyException("Solo un administrador o supervisor puede cambiar el tipo de contacto.");
        }
    }

    private static bool IsManager(IEnumerable<string> roles)
        => HasRole(roles, UserRoles.Administrator) || HasRole(roles, UserRoles.Supervisor);

    private static bool IsEmployee(IEnumerable<string> roles)
        => HasRole(roles, UserRoles.Employee);

    private static bool HasRole(IEnumerable<string> roles, string role)
        => roles.Contains(role, StringComparer.Ordinal);

    private static bool HasKnownRole(string role)
        => role is UserRoles.Administrator or UserRoles.Supervisor or UserRoles.Employee;
}
