using Bunit;
using HNCApp.Web.Components.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace HNCApp.Web.Tests;

public sealed class PasswordFieldsTests : BunitContext
{
    private readonly TestForm _form = new();
    private bool _showConfirm = true;
    private string? _generatedPassword;

    [Fact]
    public void Generate_fills_password_hides_confirm_and_shows_generated_value()
    {
        var cut = RenderFields();

        Assert.NotNull(cut.Find("#confirm-password"));

        GenerateButton(cut).Click();

        Assert.False(_showConfirm);
        Assert.NotNull(_generatedPassword);
        Assert.Equal(_generatedPassword, _form.Password);
        Assert.Equal(_generatedPassword, _form.ConfirmPassword);
        Assert.Empty(cut.FindAll("#confirm-password"));
        Assert.Equal("text", cut.Find("#new-password").GetAttribute("type"));
        Assert.Equal(_generatedPassword, cut.Find(".alert-info code").TextContent.Trim());
    }

    [Fact]
    public void Manual_password_edit_restores_confirmation_and_clears_generated_state()
    {
        var cut = RenderFields();
        GenerateButton(cut).Click();

        cut.Find("#new-password").Change("Manual123!");

        Assert.True(_showConfirm);
        Assert.Null(_generatedPassword);
        Assert.Equal("Manual123!", _form.Password);
        Assert.NotNull(cut.Find("#confirm-password"));
    }

    private IRenderedComponent<CascadingValue<EditContext>> RenderFields()
    {
        var editContext = new EditContext(_form);

        return Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(component => component.Value, editContext)
            .Add(component => component.ChildContent, (RenderFragment)(child =>
            {
                child.OpenComponent<PasswordFields>(0);
                child.AddAttribute(1, "Password", _form.Password);
                child.AddAttribute(2, "PasswordChanged", EventCallback.Factory.Create<string>(this, value => _form.Password = value));
                child.AddAttribute(3, "PasswordExpression", (System.Linq.Expressions.Expression<Func<string>>)(() => _form.Password));
                child.AddAttribute(4, "ConfirmPassword", _form.ConfirmPassword);
                child.AddAttribute(5, "ConfirmPasswordChanged", EventCallback.Factory.Create<string>(this, value => _form.ConfirmPassword = value));
                child.AddAttribute(6, "ConfirmPasswordExpression", (System.Linq.Expressions.Expression<Func<string>>)(() => _form.ConfirmPassword));
                child.AddAttribute(7, "ShowConfirm", _showConfirm);
                child.AddAttribute(8, "ShowConfirmChanged", EventCallback.Factory.Create<bool>(this, value => _showConfirm = value));
                child.AddAttribute(9, "GeneratedPasswordChanged", EventCallback.Factory.Create<string?>(this, value => _generatedPassword = value));
                child.AddAttribute(10, "PasswordId", "new-password");
                child.AddAttribute(11, "ConfirmId", "confirm-password");
                child.AddAttribute(12, "ShowGenerateButton", true);
                child.CloseComponent();
            })));
    }

    private static AngleSharp.Dom.IElement GenerateButton(IRenderedComponent<CascadingValue<EditContext>> cut)
        => cut.FindAll("button").Single(button => button.TextContent.Contains("Generar contraseña"));

    private sealed class TestForm
    {
        public string Password { get; set; } = string.Empty;

        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
