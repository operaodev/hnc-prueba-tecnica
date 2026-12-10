using Bunit;
using HNCApp.Application.Abstractions;
using HNCApp.Application.Contacts;
using HNCApp.Domain.Contacts;
using HNCApp.Domain.Users;
using HNCApp.Infrastructure.Import;
using HNCApp.Web.Components.Pages.Contacts;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Web.Tests;

public sealed class ImportPageTests : BunitContext
{
    private readonly FakeContactRepository _repository = new();
    private readonly FakePhotoStorage _photoStorage = new();

    public ImportPageTests()
    {
        Services.AddSingleton<IContactRepository>(_repository);
        Services.AddSingleton<ICurrentUser>(new FakeCurrentUser([UserRoles.Administrator]));
        Services.AddSingleton<IContactImportReader, ContactImportReader>();
        Services.AddSingleton<IContactPhotoStorage>(_photoStorage);
        Services.AddSingleton<ContactService>();
        Services.AddSingleton<ContactPhotoService>();
        Services.AddSingleton<ContactImportService>();
    }

    [Fact]
    public void Shows_valid_and_incomplete_rows_after_analysis()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo,FotoUrl
            Ana,Pérez,DNI,12345678,+51987654321,ana@example.com,Cliente,
            ,,DNI,44444444,+51944444444,sin-nombre@example.com,Cliente,
            Pedro,Rojas,DNI,1234,+51922222222,pedro@example.com,Cliente,
            """;

        var cut = Render<Import>();

        Upload(cut, csv, "contactos.csv");
        Analyze(cut);

        cut.WaitForAssertion(() => Assert.Contains("para revisar", cut.Markup));
        Assert.Contains("Ana", cut.Markup);
        Assert.Contains("Listo", cut.Markup);
        Assert.Contains("Revisar", cut.Markup);
        Assert.Contains("Ingresá el nombre.", cut.Markup);
        Assert.Contains("DNI", cut.Markup);
    }

    [Fact]
    public void Shows_counts_for_complete_and_incomplete_rows()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo,FotoUrl
            Ana,Pérez,DNI,12345678,+51987654321,ana@example.com,Cliente,
            ,,DNI,44444444,+51944444444,sin-nombre@example.com,Cliente,
            """;

        var cut = Render<Import>();

        Upload(cut, csv, "contactos.csv");
        Analyze(cut);

        cut.WaitForAssertion(() => Assert.Contains("en total", cut.Markup));

        var stats = cut.FindAll(".import-stat");
        Assert.Equal(3, stats.Count);
        Assert.Equal("2", stats[0].QuerySelector(".import-stat-value")!.TextContent.Trim());
        Assert.Equal("1", stats[1].QuerySelector(".import-stat-value")!.TextContent.Trim());
        Assert.Equal("1", stats[2].QuerySelector(".import-stat-value")!.TextContent.Trim());
    }

    [Fact]
    public void Shows_existing_document_warning()
    {
        _repository.Contacts.Add(Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com"],
            null,
            ContactType.Client));

        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo,FotoUrl
            Ana,Pérez,DNI,12345678,+51987654321,ana@example.com,Cliente,
            """;

        var cut = Render<Import>();

        Upload(cut, csv, "contactos.csv");
        Analyze(cut);

        cut.WaitForAssertion(() => Assert.Contains("Ya existe un contacto con este documento", cut.Markup));
    }

    [Fact]
    public void Rejects_unsupported_extension()
    {
        var cut = Render<Import>();

        Upload(cut, "contenido", "contactos.txt");

        cut.WaitForAssertion(() => Assert.Contains("Elegí un archivo de Excel", cut.Markup));
        Assert.DoesNotContain("Resultado del análisis", cut.Markup);
    }

    [Fact]
    public void Header_only_file_shows_empty_message()
    {
        const string csv =
            "Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo,FotoUrl";

        var cut = Render<Import>();

        Upload(cut, csv, "contactos.csv");
        Analyze(cut);

        cut.WaitForAssertion(() => Assert.Contains(
            "No encontramos contactos en la planilla",
            cut.Markup));
    }

    [Fact]
    public void Editing_a_row_updates_status_to_complete()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo,FotoUrl
            ,,DNI,44444444,+51944444444,sin-nombre@example.com,Cliente,
            """;

        var cut = Render<Import>();

        Upload(cut, csv, "contactos.csv");
        Analyze(cut);

        cut.WaitForAssertion(() => Assert.Contains("Revisar", cut.Markup));

        cut.Find("#row-1-names").Change("Ana");
        cut.Find("#row-1-surnames").Change("Pérez");

        cut.WaitForAssertion(() => Assert.Contains("Listo", cut.Markup));
        cut.WaitForAssertion(() => Assert.DoesNotContain("Ingresá el nombre.", cut.Markup));
    }

    [Fact]
    public void Editing_document_to_a_repeated_one_marks_row_incomplete()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo,FotoUrl
            Ana,Pérez,DNI,11111111,+51987654321,ana@example.com,Cliente,
            Luis,Torres,DNI,22222222,+51912345678,luis@example.com,Cliente,
            """;

        var cut = Render<Import>();

        Upload(cut, csv, "contactos.csv");
        Analyze(cut);

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".card").Count(card =>
            card.TextContent.Contains("Fila "))));

        cut.Find("#row-2-document-number").Change("11111111");

        cut.WaitForAssertion(() => Assert.Contains("repetido en la planilla", cut.Markup));
        var row = cut.FindAll(".card").Single(card => card.TextContent.Contains("Fila 2"));
        Assert.Contains("Revisar", row.TextContent);
    }

    [Fact]
    public void Adding_one_row_persists_and_removes_it()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo
            Ana,Pérez,DNI,12345678,+51987654321,ana@example.com,Cliente
            """;

        var cut = Render<Import>();

        Upload(cut, csv, "contactos.csv");
        Analyze(cut);
        cut.WaitForAssertion(() => Assert.Contains("Listo", cut.Markup));

        ClickButton(cut, "Agregar");

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));
        Assert.Contains("No quedan contactos pendientes", cut.Markup);
        Assert.DoesNotContain("Fila 1", cut.Markup);
    }

    [Fact]
    public void Adding_all_persists_complete_rows_and_keeps_incomplete_ones()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo
            Ana,Pérez,DNI,12345678,+51987654321,ana@example.com,Cliente
            ,,DNI,44444444,+51944444444,sin-nombre@example.com,Cliente
            """;

        var cut = Render<Import>();

        Upload(cut, csv, "contactos.csv");
        Analyze(cut);
        cut.WaitForAssertion(() => Assert.Contains("Revisar", cut.Markup));

        ClickButton(cut, "Agregar los listos (1)");

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));
        Assert.Contains("Se agregó 1 contacto.", cut.Markup);
        Assert.Contains("Fila 2", cut.Markup);
        Assert.Contains("Revisar", cut.Markup);
    }

    [Fact]
    public void Row_photo_is_uploaded_when_adding_contact()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo
            Ana,Pérez,DNI,12345678,+51987654321,ana@example.com,Cliente
            """;

        var cut = Render<Import>();

        Upload(cut, csv, "contactos.csv");
        Analyze(cut);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#row-1-photo")));

        var photoInput = cut.FindComponents<InputFile>()[1];
        photoInput.UploadFiles(InputFileContent.CreateFromText(
            "fake-image",
            "foto.png",
            null,
            "image/png"));

        ClickButton(cut, "Agregar");

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));
        Assert.Equal(1, _photoStorage.CallCount);
        Assert.Equal(FakePhotoStorage.UploadedUrl, _repository.Contacts[0].PhotoUrl);
    }

    private static void Upload(IRenderedComponent<Import> cut, string content, string fileName)
    {
        var input = cut.FindComponent<InputFile>();
        input.UploadFiles(InputFileContent.CreateFromText(content, fileName, null, "text/csv"));
    }

    private static void Analyze(IRenderedComponent<Import> cut)
    {
        cut.FindAll("button")
            .Single(button => button.TextContent.Contains("Revisar contactos"))
            .Click();
    }

    private static void ClickButton(IRenderedComponent<Import> cut, string label)
    {
        cut.FindAll("button")
            .Single(button => button.TextContent.Trim() == label)
            .Click();
    }
}
