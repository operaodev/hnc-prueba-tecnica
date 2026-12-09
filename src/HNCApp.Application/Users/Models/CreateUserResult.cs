namespace HNCApp.Application.Users.Models;

public sealed record CreateUserResult(
    bool Succeeded,
    Guid? UserId,
    IReadOnlyList<string> Errors)
{
    public static CreateUserResult Success(Guid userId) => new(true, userId, []);

    public static CreateUserResult Failure(params string[] errors) => new(false, null, errors);
}
