using HNCApp.Application.Users;

namespace HNCApp.Application.Tests.Users;

public sealed class PasswordGeneratorTests
{
    [Fact]
    public void Generated_password_satisfies_identity_policy()
    {
        var password = PasswordGenerator.Generate();

        Assert.True(password.Length >= 8);
        Assert.Matches("[A-Z]", password);
        Assert.Matches("[a-z]", password);
        Assert.Matches("[0-9]", password);
        Assert.Matches("[^a-zA-Z0-9]", password);
    }

    [Fact]
    public void Generated_passwords_are_different()
    {
        var first = PasswordGenerator.Generate();
        var second = PasswordGenerator.Generate();

        Assert.NotEqual(first, second);
    }
}
