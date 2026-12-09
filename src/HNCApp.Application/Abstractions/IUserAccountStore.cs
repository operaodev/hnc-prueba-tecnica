using HNCApp.Application.Users.Models;

namespace HNCApp.Application.Abstractions;

public interface IUserAccountStore
{
    Task<UserAccount?> FindByUserNameAsync(string userName, CancellationToken cancellationToken = default);

    Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken = default);

    Task<CreateUserResult> CreateAsync(NewUserAccount account, CancellationToken cancellationToken = default);

    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<int> CountActiveAdministratorsAsync(CancellationToken cancellationToken = default);
}
