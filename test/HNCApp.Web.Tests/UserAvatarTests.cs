using Bunit;
using HNCApp.Web.Components.Shared;

namespace HNCApp.Web.Tests;

public sealed class UserAvatarTests : BunitContext
{
    [Fact]
    public void Uses_initials_from_first_and_last_name()
    {
        var cut = Render<UserAvatar>(parameters => parameters
            .Add(component => component.Name, "Ana Pérez")
            .Add(component => component.Size, "lg"));

        var avatar = cut.Find(".user-avatar");

        Assert.Equal("AP", avatar.TextContent.Trim());
        Assert.Contains("user-avatar-lg", avatar.ClassName);
    }

    [Fact]
    public void Handles_single_name()
    {
        var cut = Render<UserAvatar>(parameters => parameters
            .Add(component => component.Name, "Ana"));

        Assert.Equal("A", cut.Find(".user-avatar").TextContent.Trim());
    }
}
