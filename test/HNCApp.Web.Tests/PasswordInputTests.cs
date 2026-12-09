using Bunit;
using HNCApp.Web.Components.Shared;

namespace HNCApp.Web.Tests;

public sealed class PasswordInputTests : BunitContext
{
    private string _value = "secreto";
    private bool _showPassword;

    [Fact]
    public void Toggles_password_visibility_and_keeps_value()
    {
        var cut = RenderComponent();

        Assert.Equal("password", cut.Find("#pwd").GetAttribute("type"));

        cut.Find("button").Click();

        Assert.True(_showPassword);
        Assert.Equal("text", cut.Find("#pwd").GetAttribute("type"));
        Assert.Equal("secreto", cut.Find("#pwd").GetAttribute("value"));
        Assert.Equal("Ocultar contraseña", cut.Find("button").GetAttribute("aria-label"));

        cut.Find("button").Click();

        Assert.False(_showPassword);
        Assert.Equal("password", cut.Find("#pwd").GetAttribute("type"));
        Assert.Equal("Mostrar contraseña", cut.Find("button").GetAttribute("aria-label"));
    }

    [Fact]
    public void Notifies_value_changes()
    {
        var cut = RenderComponent();

        cut.Find("#pwd").Change("nueva-clave");

        Assert.Equal("nueva-clave", _value);
    }

    private IRenderedComponent<PasswordInput> RenderComponent()
    {
        return Render<PasswordInput>(parameters => parameters
            .Add(component => component.Id, "pwd")
            .Add(component => component.Value, _value)
            .Add(component => component.ValueChanged, value => _value = value)
            .Add(component => component.ValueExpression, () => _value)
            .Add(component => component.ShowPassword, _showPassword)
            .Add(component => component.ShowPasswordChanged, value => _showPassword = value));
    }
}
