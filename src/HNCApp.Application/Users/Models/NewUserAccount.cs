namespace HNCApp.Application.Users.Models;

public sealed record NewUserAccount(
    string FullName,
    string Email,
    string Role,
    string Password);
