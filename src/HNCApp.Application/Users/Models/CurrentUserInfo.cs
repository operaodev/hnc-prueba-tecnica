namespace HNCApp.Application.Users.Models;

public sealed record CurrentUserInfo(
    Guid? Id,
    string? FullName,
    string? Email,
    IReadOnlyList<string> Roles)
{
    public static CurrentUserInfo Anonymous { get; } = new(null, null, null, []);
}
