using HNCApp.Application.Abstractions;
using HNCApp.Application.Users;
using HNCApp.Application.Users.Models;

namespace HNCApp.Application.Tests.Users;

public sealed class AuthenticationServiceTests
{
    private static readonly UserAccount ActiveAccount = new(
        Guid.NewGuid(),
        "admin@hnc.local",
        "admin@hnc.local",
        "Admin",
        ["Administrador"],
        true);

    [Fact]
    public async Task Returns_active_account_by_email()
    {
        var service = new AuthenticationService(new FakeUserAccountStore(ActiveAccount));

        var account = await service.FindActiveByEmailAsync("  admin@hnc.local  ");

        Assert.Equal(ActiveAccount, account);
    }

    [Fact]
    public async Task Returns_null_for_inactive_account()
    {
        var inactive = ActiveAccount with { IsActive = false };
        var service = new AuthenticationService(new FakeUserAccountStore(inactive));

        Assert.Null(await service.FindActiveByEmailAsync("admin@hnc.local"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Returns_null_for_blank_email(string? email)
    {
        var service = new AuthenticationService(new FakeUserAccountStore(ActiveAccount));

        Assert.Null(await service.FindActiveByEmailAsync(email));
    }

    private sealed class FakeUserAccountStore(UserAccount? account) : IUserAccountStore
    {
        public Task<UserAccount?> FindByUserNameAsync(
            string userName,
            CancellationToken cancellationToken = default)
            => Task.FromResult(account);

        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<CreateUserResult> CreateAsync(
            NewUserAccount newAccount,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<ChangePasswordResult> ChangePasswordAsync(
            Guid userId,
            string currentPassword,
            string newPassword,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<ChangePasswordResult> ResetPasswordAsync(
            Guid userId,
            string newPassword,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<int> CountActiveAdministratorsAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
