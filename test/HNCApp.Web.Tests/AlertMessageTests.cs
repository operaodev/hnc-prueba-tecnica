using Bunit;
using HNCApp.Web.Components.Shared;

namespace HNCApp.Web.Tests;

public sealed class AlertMessageTests : BunitContext
{
    [Fact]
    public void Renders_nothing_without_message()
    {
        var cut = Render<AlertMessage>();

        Assert.Empty(cut.FindAll(".alert"));
    }

    [Fact]
    public void Renders_message_with_requested_type()
    {
        var cut = Render<AlertMessage>(parameters => parameters
            .Add(component => component.Message, "Usuario creado.")
            .Add(component => component.Type, "success"));

        var alert = cut.Find(".alert");

        Assert.Contains("alert-success", alert.ClassName);
        Assert.Equal("Usuario creado.", alert.TextContent.Trim());
    }
}
