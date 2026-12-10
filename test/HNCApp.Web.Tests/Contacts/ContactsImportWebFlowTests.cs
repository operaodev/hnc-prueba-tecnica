using Microsoft.Playwright;

namespace HNCApp.Web.Tests;

[Trait("Category", "E2E")]
[Collection("web-e2e")]
public sealed class ContactsImportWebFlowTests
{
    private const string AdminEmail = "admin@hnc.local";
    private const string AdminPassword = "Admin123!";
    private const string BaseUrl = WebAppFixture.BaseUrl;

    private readonly WebAppFixture _fixture;

    public ContactsImportWebFlowTests(WebAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Admin_analyzes_a_csv_spreadsheet()
    {
        // Documentos únicos para que la prueba no dependa de los datos ya guardados.
        var stamp = DateTime.UtcNow.Ticks.ToString()[^7..];
        var firstDocument = $"8{stamp}";
        var secondDocument = $"9{stamp}";
        var csv = $"""
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo
            Ana,Pérez,DNI,{firstDocument},+51987654321,ana@example.com,Cliente
            ,,DNI,{secondDocument},+51944444444,sin-nombre@example.com,Cliente
            """;
        var csvPath = Path.Combine(Path.GetTempPath(), $"contactos-{stamp}.csv");
        await File.WriteAllTextAsync(csvPath, csv);

        var context = await SignInAsync();
        var page = await context.NewPageAsync();

        try
        {
            await OpenImportPageAsync(page);
            await AnalyzeAsync(page, csvPath);

            await page.Locator(".import-summary").WaitForAsync();
            Assert.Equal("Ana", await page.Locator("#row-1-names").InputValueAsync());
            await page.GetByText("Listo", new() { Exact = true }).First.WaitForAsync();
            await page.GetByText("Revisar", new() { Exact = true }).First.WaitForAsync();
            await page.GetByText("Ingresá el nombre.").First.WaitForAsync();

            var reviewStat = page.Locator(".import-stat").Filter(new LocatorFilterOptions
            {
                HasText = "para revisar"
            });
            Assert.NotEqual("0", (await reviewStat.Locator(".import-stat-value").InnerTextAsync()).Trim());

            await page.Locator("#row-2-names").FillAsync("Ana");
            await page.Locator("#row-2-surnames").FillAsync("Pérez");
            await page.Locator("#row-2-surnames").PressAsync("Tab");

            var editedRow = page.Locator(".import-row").Filter(new LocatorFilterOptions
            {
                HasText = "Fila 2"
            });
            await editedRow.GetByText("Listo", new() { Exact = true }).WaitForAsync();
        }
        finally
        {
            await context.CloseAsync();
            File.Delete(csvPath);
        }
    }

    [Fact]
    public async Task Admin_analyzes_an_excel_spreadsheet()
    {
        var fixturePath = FixturePath("contactos-ejemplo.xlsx");
        var context = await SignInAsync();
        var page = await context.NewPageAsync();

        try
        {
            await OpenImportPageAsync(page);
            await AnalyzeAsync(page, fixturePath);

            await page.Locator(".import-summary").WaitForAsync();
            Assert.Equal("Ana", await page.Locator("#row-1-names").InputValueAsync());
            Assert.True(await page.Locator(".import-row").CountAsync() > 0);
        }
        finally
        {
            await context.CloseAsync();
        }
    }

    private static string FixturePath(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
        Assert.True(File.Exists(path), $"No se encontró la planilla: {path}");
        return path;
    }

    private async Task<IBrowserContext> SignInAsync()
    {
        var context = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = BaseUrl
        });
        var page = await context.NewPageAsync();

        await page.GotoAsync("/login");
        await page.Locator("#email").FillAsync(AdminEmail);
        await page.Locator("#password").FillAsync(AdminPassword);
        await page.GetByRole(AriaRole.Button, new() { Name = "Ingresar" }).ClickAsync();
        await page.WaitForURLAsync($"{BaseUrl}/");

        return context;
    }

    private static async Task OpenImportPageAsync(IPage page)
    {
        await page.GotoAsync("/contacts");
        await page.GetByRole(AriaRole.Link, new() { Name = "Importar contactos" }).ClickAsync();
        await page.WaitForURLAsync("**/contacts/import");
        await page.WaitForTimeoutAsync(1500);
    }

    private static async Task AnalyzeAsync(IPage page, string fixturePath)
    {
        await page.Locator("#import-file").SetInputFilesAsync(fixturePath);
        await page.GetByRole(AriaRole.Button, new() { Name = "Revisar contactos" }).ClickAsync();
    }
}
