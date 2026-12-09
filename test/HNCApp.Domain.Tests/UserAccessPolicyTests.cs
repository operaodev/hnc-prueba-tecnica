using HNCApp.Domain.Users;

namespace HNCApp.Domain.Tests;

public sealed class UserAccessPolicyTests
{
    [Fact]
    public void Administrator_can_manage_users()
    {
        UserAccessPolicy.EnsureCanManageUsers([UserRoles.Administrator]);
    }

    [Theory]
    [InlineData(UserRoles.Supervisor)]
    [InlineData(UserRoles.Employee)]
    [InlineData("RolDesconocido")]
    public void Non_administrator_cannot_manage_users(string role)
    {
        Assert.Throws<UserPolicyException>(() => UserAccessPolicy.EnsureCanManageUsers([role]));
    }
}
