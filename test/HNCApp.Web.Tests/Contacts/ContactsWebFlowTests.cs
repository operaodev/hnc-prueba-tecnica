using Microsoft.Playwright;

namespace HNCApp.Web.Tests;

[Trait("Category", "E2E")]
[Collection("web-e2e")]
public sealed class ContactsWebFlowTests
{
    private const string AdminEmail = "admin@hnc.local";
    private const string AdminPassword = "Admin123!";
    private const string EmployeeEmail = "empleado@hnc.local";
    private const string EmployeePassword = "Ventas123!";
    private const string BaseUrl = WebAppFixture.BaseUrl;

    private readonly WebAppFixture _fixture;

    public ContactsWebFlowTests(WebAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Admin_creates_edits_and_deletes_a_contact()
    {
        var document = NewDocument();
        var email = NewEmail("admin");
        var (context, page) = await NewPageAsync();

        try
        {
            await LoginAsync(page, AdminEmail, AdminPassword);
            await page.GotoAsync("/contacts");
            await page.GetByText("Nuevo contacto").First.WaitForAsync();
            await page.WaitForTimeoutAsync(1500);

            await CreateContactAsync(
                page,
                "Contacto",
                "E2E",
                document,
                email,
                phone: string.Empty);

            var row = page.Locator($"tr:has-text('{document}')");
            await row.GetByText("Creado: Administrador HNC").WaitForAsync();
            await row.GetByText("Contacto E2E").First.ClickAsync();
            await page.GetByRole(AriaRole.Heading, new() { Name = "Contacto E2E", Level = 1 }).WaitForAsync();
            await page.GetByRole(AriaRole.Link, new() { Name = "Editar" }).ClickAsync();
            await page.WaitForURLAsync("**/edit");
            await page.WaitForTimeoutAsync(1500);

            await page.Locator("#contact-names").FillAsync("Contacto Editado");
            await page.GetByRole(AriaRole.Button, new() { Name = "Guardar cambios" }).ClickAsync();
            await page.GetByText("Contacto actualizado.").WaitForAsync();

            await page.GotoAsync("/contacts");
            var editedRow = page.Locator($"tr:has-text('{document}')");
            await editedRow.GetByText("Contacto Editado").WaitForAsync();
            await editedRow.GetByText("Actualizado: Administrador HNC").WaitForAsync();
            await page.WaitForTimeoutAsync(1500);

            await DeleteContactAsync(editedRow);

            await page.GetByText("Contacto eliminado.").WaitForAsync();
            Assert.Equal(0, await page.Locator($"tr:has-text('{document}')").CountAsync());
        }
        finally
        {
            await context.CloseAsync();
        }
    }

    [Fact]
    public async Task Employee_can_manage_clients_but_not_suppliers()
    {
        var clientDocument = NewDocument();
        var supplierDocument = NewDocument();

        var (adminContext, adminPage) = await NewPageAsync();
        IBrowserContext? employeeContext = null;

        try
        {
            await LoginAsync(adminPage, AdminEmail, AdminPassword);
            await adminPage.GotoAsync("/contacts");
            await adminPage.GetByText("Nuevo contacto").First.WaitForAsync();
            await adminPage.WaitForTimeoutAsync(1500);

            await CreateContactAsync(adminPage, "Cliente", "E2E", clientDocument, NewEmail("cliente"));
            await CreateContactAsync(
                adminPage,
                "Proveedor",
                "E2E",
                supplierDocument,
                NewEmail("proveedor"),
                supplier: true);

            var supplierRow = adminPage.Locator($"tr:has-text('{supplierDocument}')");
            var supplierEditUrl = await supplierRow
                .GetByRole(AriaRole.Link, new() { Name = "Editar" })
                .GetAttributeAsync("href");

            employeeContext = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = BaseUrl
            });
            var employeePage = await employeeContext.NewPageAsync();
            await LoginAsync(employeePage, EmployeeEmail, EmployeePassword);

            await employeePage.GotoAsync("/contacts");
            await employeePage.GetByText("Nuevo contacto").First.WaitForAsync();
            await employeePage.WaitForTimeoutAsync(1500);

            var employeeSupplierRow = employeePage.Locator($"tr:has-text('{supplierDocument}')");
            await employeeSupplierRow.WaitForAsync();
            Assert.Equal(0, await employeeSupplierRow
                .GetByRole(AriaRole.Link, new() { Name = "Editar" })
                .CountAsync());
            Assert.Equal(0, await employeeSupplierRow
                .GetByRole(AriaRole.Button, new() { Name = "Eliminar" })
                .CountAsync());
            await employeeSupplierRow.GetByText("Solo lectura").WaitForAsync();

            await employeeSupplierRow.GetByText("Proveedor E2E").First.ClickAsync();
            await employeePage
                .GetByRole(AriaRole.Heading, new() { Name = "Proveedor E2E", Level = 1 })
                .WaitForAsync();
            await employeePage
                .GetByText("Solo lectura: tu rol no puede editar este contacto.")
                .WaitForAsync();
            Assert.Equal(1, await employeePage
                .Locator("a[href='https://wa.me/51987654321']")
                .CountAsync());
            Assert.Equal(0, await employeePage
                .GetByRole(AriaRole.Link, new() { Name = "Editar" })
                .CountAsync());

            await employeePage.GotoAsync("/contacts");
            await employeePage.WaitForTimeoutAsync(1500);

            var employeeClientRow = employeePage.Locator($"tr:has-text('{clientDocument}')");
            Assert.Equal(1, await employeeClientRow
                .GetByRole(AriaRole.Link, new() { Name = "Editar" })
                .CountAsync());

            Assert.NotNull(supplierEditUrl);
            await employeePage.GotoAsync(supplierEditUrl);
            await employeePage
                .GetByText("No tenés permiso para gestionar este contacto")
                .WaitForAsync();

            await adminPage.GotoAsync("/contacts");
            await adminPage.WaitForTimeoutAsync(1500);
            await DeleteContactAsync(
                adminPage.Locator($"tr:has-text('{supplierDocument}')"));
            await DeleteContactAsync(
                adminPage.Locator($"tr:has-text('{clientDocument}')"));
        }
        finally
        {
            if (employeeContext is not null)
            {
                await employeeContext.CloseAsync();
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

        var page = await context.NewPageAsync();
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();

        return (context, page);
    }

    private static async Task LoginAsync(IPage page, string email, string password)
    {
        await page.GotoAsync("/login");
        await page.Locator("#email").FillAsync(email);
        await page.Locator("#password").FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Ingresar" }).ClickAsync();
        await page.WaitForURLAsync($"{BaseUrl}/");
    }

    private static async Task CreateContactAsync(
        IPage page,
        string names,
        string surnames,
        string document,
        string email,
        bool supplier = false,
        string phone = "987654321")
    {
        await page.GetByRole(AriaRole.Link, new() { Name = "Nuevo contacto" }).First.ClickAsync();
        await page.WaitForURLAsync("**/contacts/new");
        await page.WaitForTimeoutAsync(1500);

        await page.Locator("#contact-names").FillAsync(names);
        await page.Locator("#contact-surnames").FillAsync(surnames);
        await page.Locator("#contact-document-number").FillAsync(document);
        await page.Locator("#phone-0").FillAsync(phone);
        await page.Locator("#email-0").FillAsync(email);

        if (supplier)
        {
            await page.SelectOptionAsync("#contact-type", "Supplier");
        }

        await page.GetByRole(AriaRole.Button, new() { Name = "Crear contacto" }).ClickAsync();
        await page.WaitForURLAsync("**/contacts");
        await page.Locator($"tr:has-text('{document}')").WaitForAsync();
    }

    private static async Task DeleteContactAsync(ILocator row)
    {
        await row.GetByRole(AriaRole.Button, new() { Name = "Eliminar" }).ClickAsync();
        await row.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached
        });
    }

    private static string NewDocument()
        => Random.Shared.Next(10000000, 99999999).ToString();

    private static string NewEmail(string prefix)
        => $"e2e.{prefix}.{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}@example.com";
}
