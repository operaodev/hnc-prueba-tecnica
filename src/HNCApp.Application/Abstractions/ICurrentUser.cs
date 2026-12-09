using HNCApp.Application.Users.Models;

namespace HNCApp.Application.Abstractions;

public interface ICurrentUser
{
    Task<CurrentUserInfo> GetAsync(CancellationToken cancellationToken = default);
}
