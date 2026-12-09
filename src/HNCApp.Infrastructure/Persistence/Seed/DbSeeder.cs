using HNCApp.Domain.Users;
using HNCApp.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HNCApp.Infrastructure.Persistence.Seed;

public sealed class DbSeeder(
    AppDbContext dbContext,
    RoleManager<IdentityRole<Guid>> roleManager,
    UserManager<ApplicationUser> userManager)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);

        foreach (var role in UserRoles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(role)
            {
                Id = Guid.NewGuid()
            });

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo crear el rol '{role}': {string.Join(" ", roleResult.Errors.Select(error => error.Description))}");
            }
        }

        await EnsureUserAsync(
            "admin@hnc.local",
            "Administrador HNC",
            UserRoles.Administrator,
            "Admin123!",
            cancellationToken);

        await EnsureUserAsync(
            "supervisor@hnc.local",
            "Supervisor HNC",
            UserRoles.Supervisor,
            "Ventas123!",
            cancellationToken);

        await EnsureUserAsync(
            "empleado@hnc.local",
            "Empleado HNC",
            UserRoles.Employee,
            "Ventas123!",
            cancellationToken);

        await EnsureUserAsync(
            "empleado2@hnc.local",
            "Empleado Dos HNC",
            UserRoles.Employee,
            "Ventas123!",
            cancellationToken);
    }

    private async Task EnsureUserAsync(
        string email,
        string fullName,
        string role,
        string password,
        CancellationToken cancellationToken)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"No se pudo crear el usuario '{email}': {string.Join(" ", createResult.Errors.Select(error => error.Description))}");
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"No se pudo asignar el rol '{role}' a '{email}': {string.Join(" ", roleResult.Errors.Select(error => error.Description))}");
        }
    }
}
