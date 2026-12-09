using HNCApp.Application.Users.Models;
using HNCApp.Domain.Users;
using HNCApp.Infrastructure.Identity;
using HNCApp.Infrastructure.Persistence;
using HNCApp.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Infrastructure.Tests;

public sealed class UserAccountStoreTests : IAsyncLifetime
{
    private ServiceProvider _provider = null!;
    private UserManager<ApplicationUser> _userManager = null!;
    private RoleManager<IdentityRole<Guid>> _roleManager = null!;
    private UserAccountStore _store = null!;

    public async Task InitializeAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddDbContext<AppDbContext>(options =>
            options.UseInMemoryDatabase($"hncapp-{Guid.NewGuid()}"));

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        _provider = services.BuildServiceProvider();
        _userManager = _provider.GetRequiredService<UserManager<ApplicationUser>>();
        _roleManager = _provider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        _store = new UserAccountStore(
            _userManager,
            _provider.GetRequiredService<AppDbContext>());

        foreach (var role in UserRoles.All)
        {
            var result = await _roleManager.CreateAsync(new IdentityRole<Guid>(role)
            {
                Id = Guid.NewGuid()
            });

            Assert.True(result.Succeeded);
        }
    }

    public async Task DisposeAsync()
    {
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task CreateAsync_creates_user_with_role()
    {
        var result = await _store.CreateAsync(NewUser("nuevo@hnc.local", UserRoles.Employee));

        Assert.True(result.Succeeded);
        Assert.NotNull(result.UserId);

        var account = await _store.FindByUserNameAsync("nuevo@hnc.local");

        Assert.NotNull(account);
        Assert.Equal("Nuevo Usuario", account.FullName);
        Assert.Contains(UserRoles.Employee, account.Roles);
        Assert.True(account.IsActive);
    }

    [Fact]
    public async Task CreateAsync_rejects_duplicate_email()
    {
        await _store.CreateAsync(NewUser("duplicado@hnc.local"));

        var result = await _store.CreateAsync(NewUser("duplicado@hnc.local"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.Contains("Ya existe"));
    }

    [Fact]
    public async Task ListAsync_returns_roles_for_each_user()
    {
        await _store.CreateAsync(NewUser("admin@hnc.local", UserRoles.Administrator));
        await _store.CreateAsync(NewUser("empleado@hnc.local", UserRoles.Employee));

        var users = await _store.ListAsync();

        Assert.Equal(2, users.Count);
        Assert.Contains(users, user =>
            user.Email == "admin@hnc.local"
            && user.Roles.Contains(UserRoles.Administrator));
        Assert.Contains(users, user =>
            user.Email == "empleado@hnc.local"
            && user.Roles.Contains(UserRoles.Employee));
    }

    [Fact]
    public async Task ChangePasswordAsync_validates_current_password()
    {
        var created = await _store.CreateAsync(NewUser("cambio@hnc.local"));

        var wrongCurrent = await _store.ChangePasswordAsync(
            created.UserId!.Value,
            "Incorrecta123!",
            "Nueva123!");

        Assert.False(wrongCurrent.Succeeded);
        Assert.Contains(wrongCurrent.Errors, error => error.Contains("contraseña actual"));
    }

    [Fact]
    public async Task ChangePasswordAsync_updates_password()
    {
        var created = await _store.CreateAsync(NewUser("cambio@hnc.local"));

        var result = await _store.ChangePasswordAsync(
            created.UserId!.Value,
            "Ventas123!",
            "Nueva123!");

        Assert.True(result.Succeeded);

        var user = await _userManager.FindByIdAsync(created.UserId.Value.ToString());
        Assert.NotNull(user);
        Assert.True(await _userManager.CheckPasswordAsync(user, "Nueva123!"));
        Assert.False(await _userManager.CheckPasswordAsync(user, "Ventas123!"));
    }

    [Fact]
    public async Task ResetPasswordAsync_updates_password_without_current()
    {
        var created = await _store.CreateAsync(NewUser("reset@hnc.local"));

        var result = await _store.ResetPasswordAsync(created.UserId!.Value, "Otra123!");

        Assert.True(result.Succeeded);

        var user = await _userManager.FindByIdAsync(created.UserId.Value.ToString());
        Assert.NotNull(user);
        Assert.True(await _userManager.CheckPasswordAsync(user, "Otra123!"));
        Assert.False(await _userManager.CheckPasswordAsync(user, "Ventas123!"));
    }

    [Fact]
    public async Task DeactivateAsync_marks_inactive_and_rotates_security_stamp()
    {
        var created = await _store.CreateAsync(NewUser("inactivo@hnc.local"));
        var userBefore = await _userManager.FindByIdAsync(created.UserId!.Value.ToString());
        var stampBefore = userBefore!.SecurityStamp;

        await _store.DeactivateAsync(created.UserId.Value);

        var userAfter = await _userManager.FindByIdAsync(created.UserId.Value.ToString());
        var account = await _store.FindByUserNameAsync("inactivo@hnc.local");

        Assert.NotNull(userAfter);
        Assert.False(userAfter.IsActive);
        Assert.NotNull(userAfter.DeactivatedAt);
        Assert.NotEqual(stampBefore, userAfter.SecurityStamp);
        Assert.NotNull(account);
        Assert.False(account.IsActive);
    }

    [Fact]
    public async Task CountActiveAdministratorsAsync_counts_only_active_administrators()
    {
        var first = await _store.CreateAsync(NewUser("admin1@hnc.local", UserRoles.Administrator));
        await _store.CreateAsync(NewUser("admin2@hnc.local", UserRoles.Administrator));

        Assert.Equal(2, await _store.CountActiveAdministratorsAsync());

        await _store.DeactivateAsync(first.UserId!.Value);

        Assert.Equal(1, await _store.CountActiveAdministratorsAsync());
    }

    [Fact]
    public async Task CreateAsync_invalid_role_removes_orphan_user()
    {
        var result = await _store.CreateAsync(new NewUserAccount(
            "Nuevo Usuario",
            "sin-rol@hnc.local",
            "RolInexistente",
            "Ventas123!"));

        Assert.False(result.Succeeded);

        var user = await _userManager.FindByEmailAsync("sin-rol@hnc.local");
        Assert.Null(user);
    }

    private static NewUserAccount NewUser(
        string email,
        string role = UserRoles.Employee)
        => new("Nuevo Usuario", email, role, "Ventas123!");
}
