using Bunit;
using HNCApp.Web.Components.Shared;

namespace HNCApp.Web.Tests;

public sealed class ContactAvatarTests : BunitContext
{
    [Fact]
    public void Renders_photo_when_url_is_present()
    {
        var cut = Render<ContactAvatar>(parameters => parameters
            .Add(component => component.Name, "Ana Pérez")
            .Add(component => component.PhotoUrl, "https://example.com/ana.jpg"));

        var image = cut.Find("img");

        Assert.Equal("https://example.com/ana.jpg", image.GetAttribute("src"));
        Assert.Equal("Foto de Ana Pérez", image.GetAttribute("alt"));
    }

    [Fact]
    public void Renders_initials_when_photo_is_missing()
    {
        var cut = Render<ContactAvatar>(parameters => parameters
            .Add(component => component.Name, "Ana Pérez"));

        Assert.Empty(cut.FindAll("img"));
        Assert.Equal("AP", cut.Find(".user-avatar").TextContent);
    }
}
