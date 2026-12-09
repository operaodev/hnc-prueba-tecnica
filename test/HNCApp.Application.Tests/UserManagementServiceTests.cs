using HNCApp.Application.Abstractions;
using HNCApp.Application.Common.Exceptions;
using HNCApp.Application.Users;
using HNCApp.Application.Users.Models;
using HNCApp.Domain.Users;

namespace HNCApp.Application.Tests;

public sealed class UserManagementServiceTests
{
    private static readonly Guid AdminId = Guid.NewGuid();
    private static readonly Guid TargetId = Guid.NewGuid();

    [Fact]
    public async Task Administrator_can_create_user_with_selected_role()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(UserRoles.Administrator, store);

        var userId = await service.CreateUserAsync(new CreateUserRequest
        {
            FullName = "Nuevo Usuario",
            Email = "nuevo@hnc.local",
            Role = UserRoles.Employee,
            Password = "Ventas123!"
        });

        Assert.Equal(TargetId, userId);
        Assert.Equal(1, store.CreateCalls);
        Assert.NotNull(store.LastCreated);
        Assert.Equal(UserRoles.Employee, store.LastCreated.Role);
        Assert.Equal("nuevo@hnc.local", store.LastCreated.Email);
    }

    [Theory]
    [InlineData(UserRoles.Supervisor)]
    [InlineData(UserRoles.Employee)]
    public async Task Non_administrator_cannot_create_user(string role)
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(role, store);

        await Assert.ThrowsAsync<UserPolicyException>(() => service.CreateUserAsync(new CreateUserRequest
        {
            FullName = "Nuevo Usuario",
            Email = "nuevo@hnc.local",
            Role = UserRoles.Employee,
            Password = "Ventas123!"
        }));

        Assert.Equal(0, store.CreateCalls);
    }

    [Fact]
    public async Task Store_creation_failure_is_reported_as_validation_error()
    {
        var store = new FakeUserAccountStore
        {
            CreateFailure = ["Ya existe un usuario con ese email."]
        };
        var service = CreateService(UserRoles.Administrator, store);

        var exception = await Assert.ThrowsAsync<ValidationException>(() => service.CreateUserAsync(new CreateUserRequest
        {
            FullName = "Nuevo Usuario",
            Email = "existente@hnc.local",
            Role = UserRoles.Employee,
            Password = "Ventas123!"
        }));

        Assert.Contains("Ya existe", exception.Message);
        Assert.Equal(1, store.CreateCalls);
    }

    [Fact]
    public async Task Administrator_cannot_deactivate_self()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(UserRoles.Administrator, store, AdminId);

        await Assert.ThrowsAsync<UserPolicyException>(() => service.DeactivateUserAsync(AdminId));
        Assert.Null(store.DeactivatedId);
    }

    [Fact]
    public async Task Administrator_cannot_deactivate_last_active_administrator()
    {
        var store = new FakeUserAccountStore
        {
            ActiveAdministrators = 1,
            Target = new UserAccount(
                TargetId,
                "otro.admin@hnc.local",
                "otro.admin@hnc.local",
                "Otro Admin",
                [UserRoles.Administrator],
                true)
        };
        var service = CreateService(UserRoles.Administrator, store);

        await Assert.ThrowsAsync<UserPolicyException>(() => service.DeactivateUserAsync(TargetId));
        Assert.Null(store.DeactivatedId);
    }

    [Fact]
    public async Task Administrator_can_deactivate_employee()
    {
        var store = new FakeUserAccountStore
        {
            Target = new UserAccount(
                TargetId,
                "empleado@hnc.local",
                "empleado@hnc.local",
                "Empleado",
                [UserRoles.Employee],
                true)
        };
        var service = CreateService(UserRoles.Administrator, store);

        await service.DeactivateUserAsync(TargetId);

        Assert.Equal(TargetId, store.DeactivatedId);
    }

    [Fact]
    public async Task Non_administrator_cannot_list_users()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(UserRoles.Supervisor, store);

        await Assert.ThrowsAsync<UserPolicyException>(() => service.ListUsersAsync());
    }

    [Fact]
    public async Task Administrator_can_reset_another_user_password_without_current_password()
    {
        var store = new FakeUserAccountStore
        {
            Target = ActiveUser(TargetId, UserRoles.Employee)
        };
        var service = CreateService(UserRoles.Administrator, store);

        await service.ChangePasswordAsync(new ChangePasswordRequest
        {
            UserId = TargetId,
            NewPassword = "Nueva123!"
        });

        Assert.Equal(1, store.ResetPasswordCalls);
        Assert.Equal(0, store.ChangePasswordCalls);
        Assert.Equal(TargetId, store.LastPasswordUserId);
        Assert.Null(store.LastCurrentPassword);
    }

    [Fact]
    public async Task Non_administrator_cannot_reset_another_user_password()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(UserRoles.Supervisor, store);

        await Assert.ThrowsAsync<UserPolicyException>(() => service.ChangePasswordAsync(new ChangePasswordRequest
        {
            UserId = TargetId,
            NewPassword = "Nueva123!"
        }));

        Assert.Equal(0, store.ResetPasswordCalls);
        Assert.Equal(0, store.ChangePasswordCalls);
    }

    [Fact]
    public async Task User_can_change_own_password_with_current_password()
    {
        var store = new FakeUserAccountStore
        {
            Target = ActiveUser(AdminId, UserRoles.Employee)
        };
        var service = CreateService(UserRoles.Employee, store, AdminId);

        await service.ChangePasswordAsync(new ChangePasswordRequest
        {
            CurrentPassword = "Actual123!",
            NewPassword = "Nueva123!"
        });

        Assert.Equal(1, store.ChangePasswordCalls);
        Assert.Equal(0, store.ResetPasswordCalls);
        Assert.Equal(AdminId, store.LastPasswordUserId);
        Assert.Equal("Actual123!", store.LastCurrentPassword);
    }

    [Fact]
    public async Task Changing_own_password_requires_current_password()
    {
        var store = new FakeUserAccountStore
        {
            Target = ActiveUser(AdminId, UserRoles.Administrator)
        };
        var service = CreateService(UserRoles.Administrator, store, AdminId);

        await Assert.ThrowsAsync<ValidationException>(() => service.ChangePasswordAsync(new ChangePasswordRequest
        {
            NewPassword = "Nueva123!"
        }));

        Assert.Equal(0, store.ChangePasswordCalls);
        Assert.Equal(0, store.ResetPasswordCalls);
    }

    [Fact]
    public async Task Password_change_failure_is_reported_as_validation_error()
    {
        var store = new FakeUserAccountStore
        {
            Target = ActiveUser(AdminId, UserRoles.Employee),
            PasswordChangeFailure = ["La contraseña actual no es correcta."]
        };
        var service = CreateService(UserRoles.Employee, store, AdminId);

        var exception = await Assert.ThrowsAsync<ValidationException>(() => service.ChangePasswordAsync(new ChangePasswordRequest
        {
            CurrentPassword = "Incorrecta123!",
            NewPassword = "Nueva123!"
        }));

        Assert.Contains("contraseña actual", exception.Message);
    }

    private static UserAccount ActiveUser(Guid id, string role)
        => new(
            id,
            "usuario@hnc.local",
            "usuario@hnc.local",
            "Usuario",
            [role],
            true);

    private static UserManagementService CreateService(
        string role,
        FakeUserAccountStore store,
        Guid? userId = null)
    {
        var currentUser = new CurrentUserInfo(
            userId ?? AdminId,
            "Actor",
            "actor@hnc.local",
            [role]);

        return new UserManagementService(store, new FakeCurrentUser(currentUser));
    }

    private sealed class FakeCurrentUser(CurrentUserInfo info) : ICurrentUser
    {
        public Task<CurrentUserInfo> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(info);
    }

    private sealed class FakeUserAccountStore : IUserAccountStore
    {
        public int CreateCalls { get; private set; }

        public Guid? DeactivatedId { get; private set; }

        public int ActiveAdministrators { get; set; } = 1;

        public UserAccount? Target { get; set; }

        public NewUserAccount? LastCreated { get; private set; }

        public string[] CreateFailure { get; set; } = [];

        public string[] PasswordChangeFailure { get; set; } = [];

        public int ChangePasswordCalls { get; private set; }

        public int ResetPasswordCalls { get; private set; }

        public Guid? LastPasswordUserId { get; private set; }

        public string? LastCurrentPassword { get; private set; }

        public string? LastNewPassword { get; private set; }

        public Task<UserAccount?> FindByUserNameAsync(
            string userName,
            CancellationToken cancellationToken = default)
            => Task.FromResult<UserAccount?>(null);

        public Task<UserAccount?> FindByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Target);

        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<UserAccount>>([]);

        public Task<CreateUserResult> CreateAsync(
            NewUserAccount account,
            CancellationToken cancellationToken = default)
        {
            CreateCalls++;
            LastCreated = account;

            return Task.FromResult(
                CreateFailure.Length > 0
                    ? CreateUserResult.Failure(CreateFailure)
                    : CreateUserResult.Success(TargetId));
        }

        public Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
        {
            DeactivatedId = id;
            return Task.CompletedTask;
        }

        public Task<ChangePasswordResult> ChangePasswordAsync(
            Guid userId,
            string currentPassword,
            string newPassword,
            CancellationToken cancellationToken = default)
        {
            ChangePasswordCalls++;
            LastPasswordUserId = userId;
            LastCurrentPassword = currentPassword;
            LastNewPassword = newPassword;

            return Task.FromResult(
                PasswordChangeFailure.Length > 0
                    ? ChangePasswordResult.Failure(PasswordChangeFailure)
                    : ChangePasswordResult.Success());
        }

        public Task<ChangePasswordResult> ResetPasswordAsync(
            Guid userId,
            string newPassword,
            CancellationToken cancellationToken = default)
        {
            ResetPasswordCalls++;
            LastPasswordUserId = userId;
            LastNewPassword = newPassword;

            return Task.FromResult(
                PasswordChangeFailure.Length > 0
                    ? ChangePasswordResult.Failure(PasswordChangeFailure)
                    : ChangePasswordResult.Success());
        }

        public Task<int> CountActiveAdministratorsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(ActiveAdministrators);
    }
}
