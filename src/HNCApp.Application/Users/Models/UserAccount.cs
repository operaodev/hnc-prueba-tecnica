namespace HNCApp.Application.Users.Models;

public sealed record UserAccount(
    Guid Id,
    string UserName,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    bool IsActive);
