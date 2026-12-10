using Microsoft.Playwright;

namespace HNCApp.Web.Tests;

[Trait("Category", "E2E")]
[Collection("web-e2e")]
public sealed class WebFlowTests
{
    private const string AdminEmail = "admin@hnc.local";
    private const string AdminPassword = "Admin123!";
    private const string BaseUrl = WebAppFixture.BaseUrl;

    private readonly WebAppFixture _fixture;

    public WebFlowTests(WebAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Login_validates_credentials_and_toggles_password_visibility()
    {
        var (context, page) = await NewPageAsync();
        try
        {
            await page.GotoAsync("/");
            await page.WaitForURLAsync("**/login**");

            await page.GetByRole(AriaRole.Button, new() { Name = "Mostrar contraseña" }).ClickAsync();
            Assert.Equal("text", await page.Locator("#password").GetAttributeAsync("type"));

            await page.GetByRole(AriaRole.Button, new() { Name = "Ocultar contraseña" }).ClickAsync();
            Assert.Equal("password", await page.Locator("#password").GetAttributeAsync("type"));

            await page.Locator("#email").FillAsync(AdminEmail);
            await page.Locator("#password").FillAsync("Incorrecta123!");
            await page.GetByRole(AriaRole.Button, new() { Name = "Ingresar" }).ClickAsync();
            await page.GetByText("Usuario o contraseña incorrectos.").WaitForAsync();

            await LoginAsAdminAsync(page);
        }
        finally
        {
            await context.CloseAsync();
        }
    }

    [Fact]
    public async Task Admin_creates_authorizes_and_deactivates_a_user()
    {
        var email = $"e2e.create.{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}@hnc.local";

        var (adminContext, adminPage) = await NewPageAsync();
        IBrowserContext? userContext = null;
        IBrowserContext? blockedContext = null;

        try
        {
            await LoginAsAdminAsync(adminPage);
            await GoToUsersAsync(adminPage);

            var selfRow = adminPage.Locator($"tr:has-text('{AdminEmail}')");
            Assert.Equal(0, await selfRow.GetByRole(AriaRole.Button, new() { Name = "Contraseña" }).CountAsync());
            Assert.Equal(0, await selfRow.GetByRole(AriaRole.Button, new() { Name = "Desactivar" }).CountAsync());
            await selfRow.GetByRole(AriaRole.Link, new() { Name = "Mi contraseña" }).WaitForAsync();

            var password = await CreateUserWithGeneratedPasswordAsync(adminPage, email);
            await adminPage.GetByText($"Contraseña generada: {password}").WaitForAsync();

            userContext = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = BaseUrl
            });
            var userPage = await userContext.NewPageAsync();
            await LoginAsync(userPage, email, password);
            await userPage.WaitForURLAsync($"{BaseUrl}/");

            await userPage.GotoAsync("/admin/users");
            await userPage.GetByText("Acceso denegado").WaitForAsync();
            Assert.Contains("/access-denied", userPage.Url);

            await GoToUsersAsync(adminPage);
            await DeactivateUserAsync(adminPage, email);

            blockedContext = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = BaseUrl
            });
            var blockedPage = await blockedContext.NewPageAsync();
            await LoginAsync(blockedPage, email, password);
            await blockedPage.GetByText("Usuario o contraseña incorrectos.").WaitForAsync();
        }
        finally
        {
            if (blockedContext is not null)
            {
                await blockedContext.CloseAsync();
            }

            if (userContext is not null)
            {
                await userContext.CloseAsync();
            }

            await adminContext.CloseAsync();
        }
    }

    [Fact]
    public async Task Admin_resets_a_password_and_the_owner_changes_it()
    {
        var email = $"e2e.password.{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}@hnc.local";

        var (adminContext, adminPage) = await NewPageAsync();
        IBrowserContext? userContext = null;

        try
        {
            await LoginAsAdminAsync(adminPage);
            await GoToUsersAsync(adminPage);
            await CreateUserWithGeneratedPasswordAsync(adminPage, email);
            await GoToUsersAsync(adminPage);

            var row = adminPage.Locator($"tr:has-text('{email}')");
            await row.GetByRole(AriaRole.Button, new() { Name = "Contraseña" }).ClickAsync();

            var resetCard = adminPage.Locator(".card:has-text('Cambiar contraseña de Usuario E2E')");
            await resetCard.WaitForAsync();
            await resetCard.GetByRole(AriaRole.Button, new() { Name = "Generar contraseña" }).ClickAsync();
            await adminPage.Locator("#reset-password-confirm").WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached
            });

            var resetPassword = await resetCard.Locator(".alert-info code").InnerTextAsync();
            await resetCard.GetByRole(AriaRole.Button, new() { Name = "Guardar contraseña" }).ClickAsync();
            await adminPage.GetByText($"Contraseña generada: {resetPassword}").WaitForAsync();

            userContext = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = BaseUrl
            });
            var userPage = await userContext.NewPageAsync();
            await LoginAsync(userPage, email, resetPassword);
            await userPage.WaitForURLAsync($"{BaseUrl}/");

            await userPage.GotoAsync("/account/password");
            await userPage.Locator("#current-password").WaitForAsync();
            await userPage.WaitForTimeoutAsync(1500);
            await userPage.Locator("#current-password").FillAsync(resetPassword);
            await userPage.GetByRole(AriaRole.Button, new() { Name = "Generar contraseña" }).ClickAsync();
            await userPage.Locator("#confirm-password").WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached
            });

            var finalPassword = await userPage.Locator(".alert-info code").InnerTextAsync();
            await userPage.GetByRole(AriaRole.Button, new() { Name = "Cambiar contraseña" }).ClickAsync();
            await userPage.GetByText("Contraseña actualizada.").WaitForAsync();
            Assert.Equal(finalPassword, await userPage.Locator(".alert-info code").InnerTextAsync());

            await userPage.Locator("form[action='/logout'] button").Nth(1).ClickAsync();
            await userPage.WaitForURLAsync("**/login**");
            await LoginAsync(userPage, email, finalPassword);
            await userPage.WaitForURLAsync($"{BaseUrl}/");

            await GoToUsersAsync(adminPage);
            await DeactivateUserAsync(adminPage, email);
        }
        finally
        {
            if (userContext is not null)
            {
                await userContext.CloseAsync();
            }

            await adminContext.CloseAsync();
        }
    }

    private async Task<(IBrowserContext Context, IPage Page)> NewPageAsync()
    {
        var context = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = BaseUrl
        });

        return (context, await context.NewPageAsync());
    }

    private static async Task LoginAsync(IPage page, string email, string password)
    {
        await page.GotoAsync("/login");
        await page.Locator("#email").FillAsync(email);
        await page.Locator("#password").FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Ingresar" }).ClickAsync();
    }

    private static async Task LoginAsAdminAsync(IPage page)
    {
        await LoginAsync(page, AdminEmail, AdminPassword);
        await page.WaitForURLAsync($"{BaseUrl}/");
        await page.GetByRole(AriaRole.Heading, new() { Name = "Hola, Administrador HNC" }).WaitForAsync();
    }

    private static async Task GoToUsersAsync(IPage page)
    {
        await page.GotoAsync("/admin/users");
        await page.GetByText("Nuevo usuario").WaitForAsync();
        await page.WaitForTimeoutAsync(1500);
    }

    private static async Task<string> CreateUserWithGeneratedPasswordAsync(IPage page, string email)
    {
        await page.Locator("#full-name").FillAsync("Usuario E2E");
        await page.Locator("#new-email").FillAsync(email);
        await page.SelectOptionAsync("#role", "Empleado");

        await page.GetByRole(AriaRole.Button, new() { Name = "Generar contraseña" }).ClickAsync();
        await page.Locator("#confirm-password").WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached
        });
        Assert.Equal("text", await page.Locator("#new-password").GetAttributeAsync("type"));
        Assert.Equal(0, await page.Locator(".validation-message").CountAsync());

        var password = await page.Locator(".alert-info code").First.InnerTextAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Crear usuario" }).ClickAsync();
        await page.GetByText("Usuario creado.").WaitForAsync();

        return password;
    }

    private static async Task DeactivateUserAsync(IPage page, string email)
    {
        var row = page.Locator($"tr:has-text('{email}')");
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await row.GetByRole(AriaRole.Button, new() { Name = "Desactivar" }).ClickAsync();
        await page.GetByText("Usuario desactivado.").WaitForAsync();
    }
}
