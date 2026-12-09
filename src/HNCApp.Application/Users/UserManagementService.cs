using HNCApp.Application.Abstractions;
using HNCApp.Application.Common.Exceptions;
using HNCApp.Application.Users.Models;
using HNCApp.Domain.Users;

namespace HNCApp.Application.Users;

public sealed class UserManagementService(
    IUserAccountStore userAccountStore,
    ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<UserListItem>> ListUsersAsync(CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        UserAccessPolicy.EnsureCanManageUsers(actor.Roles);

        var accounts = await userAccountStore.ListAsync(cancellationToken);

        return [.. accounts
            .Select(account => new UserListItem(
                account.Id,
                account.FullName,
                account.Email,
                account.Roles.Count > 0 ? account.Roles[0] : string.Empty,
                account.IsActive))];
    }

    public async Task<Guid> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        UserAccessPolicy.EnsureCanManageUsers(actor.Roles);

        var fullName = request.FullName.Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ValidationException("El nombre completo es obligatorio.");
        }

        var email = request.Email.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ValidationException("El email es obligatorio.");
        }

        if (!UserRoles.IsValid(request.Role))
        {
            throw new ValidationException("El rol seleccionado no es válido.");
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationException("La contraseña es obligatoria.");
        }

        var result = await userAccountStore.CreateAsync(
            new NewUserAccount(fullName, email, request.Role, request.Password),
            cancellationToken);

        if (!result.Succeeded || result.UserId is null)
        {
            throw new ValidationException(string.Join(" ", result.Errors));
        }

        return result.UserId.Value;
    }

    public async Task DeactivateUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        UserAccessPolicy.EnsureCanManageUsers(actor.Roles);

        if (actor.Id == userId)
        {
            throw new UserPolicyException("No podés desactivar tu propia cuenta.");
        }

        var target = await userAccountStore.FindByIdAsync(userId, cancellationToken)
            ?? throw new ValidationException("El usuario no existe.");

        if (!target.IsActive)
        {
            throw new ValidationException("El usuario ya está desactivado.");
        }

        if (target.Roles.Contains(UserRoles.Administrator, StringComparer.Ordinal))
        {
            var activeAdministrators = await userAccountStore.CountActiveAdministratorsAsync(cancellationToken);
            if (activeAdministrators <= 1)
            {
                throw new UserPolicyException("No se puede desactivar al último administrador activo.");
            }
        }

        await userAccountStore.DeactivateAsync(userId, cancellationToken);
    }

    public async Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        if (actor.Id is null)
        {
            throw new UserPolicyException("No hay un usuario autenticado.");
        }

        var targetUserId = request.UserId ?? actor.Id.Value;
        var isSelf = targetUserId == actor.Id.Value;

        if (!isSelf)
        {
            UserAccessPolicy.EnsureCanManageUsers(actor.Roles);
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword))
        {
            throw new ValidationException("La nueva contraseña es obligatoria.");
        }

        var target = await userAccountStore.FindByIdAsync(targetUserId, cancellationToken)
            ?? throw new ValidationException("El usuario no existe.");

        if (!target.IsActive)
        {
            throw new ValidationException("No se puede cambiar la contraseña de un usuario desactivado.");
        }

        ChangePasswordResult result;

        if (isSelf)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword))
            {
                throw new ValidationException("La contraseña actual es obligatoria.");
            }

            result = await userAccountStore.ChangePasswordAsync(
                targetUserId,
                request.CurrentPassword,
                request.NewPassword,
                cancellationToken);
        }
        else
        {
            result = await userAccountStore.ResetPasswordAsync(
                targetUserId,
                request.NewPassword,
                cancellationToken);
        }

        if (!result.Succeeded)
        {
            throw new ValidationException(string.Join(" ", result.Errors));
        }
    }
}
