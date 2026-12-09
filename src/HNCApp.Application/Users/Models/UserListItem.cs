namespace HNCApp.Application.Users.Models;

public sealed record UserListItem(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive);
