namespace HNCApp.Application.Users.Models;

public sealed record ChangePasswordResult(
    bool Succeeded,
    IReadOnlyList<string> Errors)
{
    public static ChangePasswordResult Success() => new(true, []);

    public static ChangePasswordResult Failure(params string[] errors) => new(false, errors);
}
