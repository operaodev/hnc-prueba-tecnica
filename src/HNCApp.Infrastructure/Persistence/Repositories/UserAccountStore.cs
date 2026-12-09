using HNCApp.Application.Abstractions;
using HNCApp.Application.Users.Models;
using HNCApp.Domain.Users;
using HNCApp.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HNCApp.Infrastructure.Persistence.Repositories;

public sealed class UserAccountStore(
    UserManager<ApplicationUser> userManager,
    AppDbContext dbContext) : IUserAccountStore
{
    public async Task<UserAccount?> FindByUserNameAsync(
        string userName,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByNameAsync(userName);
        return user is null ? null : await MapAsync(user);
    }

    public async Task<UserAccount?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        return user is null ? null : await MapAsync(user);
    }

    public async Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken = default)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .OrderBy(user => user.FullName)
            .ToListAsync(cancellationToken);

        var rolesByUser = await GetRolesByUserAsync(
            users.Select(user => user.Id).ToList(),
            cancellationToken);

        return users
            .Select(user => Map(
                user,
                rolesByUser.TryGetValue(user.Id, out var roles) ? roles : []))
            .ToList();
    }

    public async Task<CreateUserResult> CreateAsync(
        NewUserAccount account,
        CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = account.Email,
            Email = account.Email,
            EmailConfirmed = true,
            FullName = account.FullName,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, account.Password);
        if (!createResult.Succeeded)
        {
            return CreateUserResult.Failure(Translate(createResult.Errors));
        }

        IdentityResult roleResult;
        try
        {
            roleResult = await userManager.AddToRoleAsync(user, account.Role);
        }
        catch (InvalidOperationException)
        {
            await userManager.DeleteAsync(user);
            return CreateUserResult.Failure("El rol seleccionado no es válido.");
        }

        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return CreateUserResult.Failure(Translate(roleResult.Errors));
        }

        return CreateUserResult.Success(user.Id);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString())
            ?? throw new InvalidOperationException("Usuario no encontrado.");

        if (!user.IsActive)
        {
            return;
        }

        user.IsActive = false;
        user.DeactivatedAt = DateTimeOffset.UtcNow;

        // UpdateSecurityStampAsync también persiste IsActive y DeactivatedAt.
        var updateResult = await userManager.UpdateSecurityStampAsync(user);
        if (!updateResult.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", updateResult.Errors.Select(error => error.Description)));
        }
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("Usuario no encontrado.");

        // Identity rota el security stamp al cambiar la contraseña, invalidando sesiones.
        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        return result.Succeeded
            ? ChangePasswordResult.Success()
            : ChangePasswordResult.Failure(Translate(result.Errors));
    }

    public async Task<ChangePasswordResult> ResetPasswordAsync(
        Guid userId,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("Usuario no encontrado.");

        var token = await userManager.GeneratePasswordResetTokenAsync(user);

        // Identity rota el security stamp al resetear la contraseña, invalidando sesiones.
        var result = await userManager.ResetPasswordAsync(user, token, newPassword);

        return result.Succeeded
            ? ChangePasswordResult.Success()
            : ChangePasswordResult.Failure(Translate(result.Errors));
    }

    public async Task<int> CountActiveAdministratorsAsync(CancellationToken cancellationToken = default)
    {
        var administrators = await userManager.GetUsersInRoleAsync(UserRoles.Administrator);
        return administrators.Count(user => user.IsActive);
    }

    private async Task<UserAccount> MapAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return Map(user, roles);
    }

    private static UserAccount Map(ApplicationUser user, IEnumerable<string> roles)
    {
        return new UserAccount(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            user.FullName,
            roles.ToList(),
            user.IsActive);
    }

    private async Task<Dictionary<Guid, List<string>>> GetRolesByUserAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var rows = await (
                from userRole in dbContext.UserRoles.AsNoTracking()
                join role in dbContext.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                where userIds.Contains(userRole.UserId)
                select new
                {
                    userRole.UserId,
                    RoleName = role.Name!
                })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(row => row.UserId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => row.RoleName).ToList());
    }

    private static string[] Translate(IEnumerable<IdentityError> errors)
    {
        return errors
            .Select(error => error.Code switch
            {
                "DuplicateUserName" or "DuplicateEmail" => "Ya existe un usuario con ese email.",
                "PasswordTooShort" => "La contraseña debe tener al menos 8 caracteres.",
                "PasswordRequiresNonAlphanumeric" => "La contraseña debe incluir un carácter especial.",
                "PasswordRequiresDigit" => "La contraseña debe incluir un número.",
                "PasswordRequiresLower" => "La contraseña debe incluir una minúscula.",
                "PasswordRequiresUpper" => "La contraseña debe incluir una mayúscula.",
                "PasswordMismatch" => "La contraseña actual no es correcta.",
                "InvalidToken" => "No se pudo restablecer la contraseña.",
                _ => error.Description
            })
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}
