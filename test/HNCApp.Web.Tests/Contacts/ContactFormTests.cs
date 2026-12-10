using Bunit;
using HNCApp.Application.Abstractions;
using HNCApp.Application.Contacts;
using HNCApp.Domain.Contacts;
using HNCApp.Domain.Users;
using HNCApp.Web.Components.Pages.Contacts;
using HNCApp.Web.Services;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Web.Tests;

public sealed class ContactFormTests : BunitContext
{
    private readonly FakeContactRepository _repository = new();
    private readonly FakeCurrentUser _currentUser = new([UserRoles.Administrator]);
    private readonly FakePhotoStorage _photoStorage = new();

    public ContactFormTests()
    {
        Services.AddSingleton<IContactRepository>(_repository);
        Services.AddSingleton<ICurrentUser>(_currentUser);
        Services.AddSingleton<IContactPhotoStorage>(_photoStorage);
        Services.AddSingleton<ContactService>();
        Services.AddSingleton<ContactPhotoService>();
        Services.AddSingleton<PhoneNumberService>();

        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Administrator_creates_a_client()
    {
        var cut = Render<ContactForm>();

        FillRequiredFields(cut, "12345678");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));

        var contact = Assert.Single(_repository.Contacts);
        Assert.Equal("Ana", contact.Names);
        Assert.Equal("Pérez", contact.Surnames);
        Assert.Equal("12345678", contact.Document.Number);
        Assert.Equal(ContactType.Client, contact.Type);
    }

    [Fact]
    public void Administrator_creates_a_supplier()
    {
        var cut = Render<ContactForm>();

        FillRequiredFields(cut, "12345678");
        cut.Find("#contact-type").Change(nameof(ContactType.Supplier));
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));

        Assert.Equal(ContactType.Supplier, _repository.Contacts[0].Type);
    }

    [Fact]
    public void Employee_can_only_create_clients()
    {
        _currentUser.Roles.Clear();
        _currentUser.Roles.Add(UserRoles.Employee);

        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));
        Assert.Empty(cut.FindAll("#contact-type"));
        Assert.DoesNotContain(cut.FindAll("option"), option => option.TextContent.Trim() == "Proveedor");

        FillRequiredFields(cut, "12345678");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));
        Assert.Equal(ContactType.Client, _repository.Contacts[0].Type);
    }

    [Fact]
    public void Employee_cannot_edit_a_supplier()
    {
        _currentUser.Roles.Clear();
        _currentUser.Roles.Add(UserRoles.Employee);

        var supplier = NewContact("Luis", "Torres", "87654321", ContactType.Supplier);
        _repository.Contacts.Add(supplier);

        var cut = Render<ContactForm>(parameters => parameters.Add(component => component.Id, supplier.Id));

        cut.WaitForAssertion(() => Assert.Contains(
            "No tenés permiso para gestionar este contacto",
            cut.Markup));
        Assert.Empty(cut.FindAll("form"));
    }

    [Fact]
    public void Administrator_edits_a_contact()
    {
        var contact = NewContact("Ana", "Pérez", "12345678", ContactType.Client);
        _repository.Contacts.Add(contact);

        var cut = Render<ContactForm>(parameters => parameters.Add(component => component.Id, contact.Id));

        cut.WaitForAssertion(() => Assert.Equal("Ana", cut.Find("#contact-names").GetAttribute("value")));

        cut.Find("#contact-names").Change("Ana María");
        cut.Find("#contact-document-number").Change("87654321");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Contains("Contacto actualizado.", cut.Markup));
        Assert.Equal("Ana María", contact.Names);
        Assert.Equal("87654321", contact.Document.Number);
    }

    [Fact]
    public void Photo_is_previewed_on_selection_and_uploaded_only_when_saving()
    {
        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));

        var input = cut.FindComponent<InputFile>();
        input.UploadFiles(InputFileContent.CreateFromText("fake-image", "foto.png", null, "image/png"));

        cut.WaitForAssertion(() => Assert.StartsWith(
            "data:image/png;base64,",
            cut.Find("img").GetAttribute("src")));
        Assert.Equal(0, _photoStorage.CallCount);

        cut.Find("#contact-names").Change("Ana");
        cut.Find("#contact-surnames").Change("Pérez");
        cut.Find("#contact-document-number").Change("12345678");
        cut.Find("#email-0").Change("ana@example.com");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));
        Assert.Equal(1, _photoStorage.CallCount);
        Assert.Equal("foto.png", _photoStorage.LastFileName);
        Assert.Equal(FakePhotoStorage.UploadedUrl, _repository.Contacts[0].PhotoUrl);
    }

    [Fact]
    public void Form_does_not_expose_the_photo_url()
    {
        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#photo-file")));
        Assert.Empty(cut.FindAll("#photo-url"));
    }

    [Fact]
    public void Required_fields_are_validated_before_calling_the_service()
    {
        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));
        cut.Find("#contact-names").Change(string.Empty);
        cut.Find("#contact-surnames").Change(string.Empty);
        cut.Find("#contact-document-number").Change(string.Empty);
        cut.Find("form").Submit();

        Assert.Empty(_repository.Contacts);
        Assert.Contains("Los nombres son obligatorios.", cut.Markup);
        Assert.Contains("Los apellidos son obligatorios.", cut.Markup);
        Assert.Contains("El número de documento es obligatorio.", cut.Markup);
    }

    [Fact]
    public void Edit_page_shows_audit_information()
    {
        var contact = Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com"],
            null,
            ContactType.Client,
            new ContactAudit(Guid.NewGuid(), "Creador HNC", DateTimeOffset.UtcNow.AddDays(-1)));

        _repository.Contacts.Add(contact);

        var cut = Render<ContactForm>(parameters => parameters.Add(component => component.Id, contact.Id));

        cut.WaitForAssertion(() => Assert.Contains("Creado por", cut.Markup));
        Assert.Contains("Creador HNC", cut.Markup);
    }

    [Fact]
    public void Rejects_contact_without_phones_or_emails()
    {
        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));
        cut.Find("#contact-names").Change("Ana");
        cut.Find("#contact-surnames").Change("Pérez");
        cut.Find("#contact-document-number").Change("12345678");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Contains(
            "El contacto debe tener al menos un teléfono o un correo.",
            cut.Markup));
        Assert.Empty(_repository.Contacts);
    }

    [Fact]
    public void Peruvian_phone_is_stored_with_country_code()
    {
        var cut = Render<ContactForm>();

        FillRequiredFields(cut, "12345678");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));
        Assert.Equal("+51987654321", Assert.Single(_repository.Contacts[0].Phones).Value);
    }

    [Fact]
    public void International_phone_is_stored_in_e164()
    {
        var cut = Render<ContactForm>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));

        cut.Find("#contact-names").Change("Ana");
        cut.Find("#contact-surnames").Change("Pérez");
        cut.Find("#contact-document-number").Change("12345678");
        cut.Find("#email-0").Change("ana@example.com");
        cut.Find("#phone-country-0").Change("US");
        cut.Find("#phone-0").Change("6502530000");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));
        Assert.Equal("+16502530000", Assert.Single(_repository.Contacts[0].Phones).Value);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("9876543210")]
    public void Invalid_peruvian_phone_shows_a_specific_error(string phone)
    {
        var cut = Render<ContactForm>();

        FillRequiredFields(cut, "12345678");
        cut.Find("#phone-0").Change(phone);
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Contains("no es válido para Perú", cut.Markup));
        Assert.Empty(_repository.Contacts);
    }

    [Fact]
    public void Invalid_international_phone_shows_the_country_error()
    {
        var cut = Render<ContactForm>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));

        cut.Find("#contact-names").Change("Ana");
        cut.Find("#contact-surnames").Change("Pérez");
        cut.Find("#contact-document-number").Change("12345678");
        cut.Find("#email-0").Change("ana@example.com");
        cut.Find("#phone-country-0").Change("US");
        cut.Find("#phone-0").Change("123");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() =>
            Assert.Contains("El teléfono no es válido para", cut.Markup));
        Assert.Empty(_repository.Contacts);
    }

    [Fact]
    public void Edit_loads_phone_country_and_local_number()
    {
        var contact = Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com"],
            null,
            ContactType.Client);

        _repository.Contacts.Add(contact);

        var cut = Render<ContactForm>(parameters => parameters.Add(component => component.Id, contact.Id));

        cut.WaitForAssertion(() => Assert.Equal("987654321", cut.Find("#phone-0").GetAttribute("value")));
        Assert.Equal("PE", cut.Find("#phone-country-0").GetAttribute("value"));

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Contains("Contacto actualizado.", cut.Markup));
        Assert.Equal("+51987654321", Assert.Single(contact.Phones).Value);
    }

    [Fact]
    public void Phone_placeholder_matches_the_selected_country()
    {
        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() =>
            Assert.Equal("912 345 678", cut.Find("#phone-0").GetAttribute("placeholder")));

        cut.Find("#phone-country-0").Change("US");

        cut.WaitForAssertion(() =>
            Assert.Equal("(201) 555-0123", cut.Find("#phone-0").GetAttribute("placeholder")));
    }

    [Fact]
    public void Sets_frontend_limits_for_text_inputs()
    {
        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));
        Assert.Equal("100", cut.Find("#contact-names").GetAttribute("maxlength"));
        Assert.Equal("100", cut.Find("#contact-surnames").GetAttribute("maxlength"));
        Assert.Equal("8", cut.Find("#contact-document-number").GetAttribute("maxlength"));
        Assert.Equal("20", cut.Find("#phone-0").GetAttribute("maxlength"));
        Assert.Equal("254", cut.Find("#email-0").GetAttribute("maxlength"));

        cut.Find("#contact-document-type").Change(nameof(DocumentType.ForeignerCard));

        cut.WaitForAssertion(() =>
            Assert.Equal("12", cut.Find("#contact-document-number").GetAttribute("maxlength")));
    }

    [Fact]
    public void Whitespace_only_required_fields_are_rejected()
    {
        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));
        cut.Find("#contact-names").Change("   ");
        cut.Find("#contact-surnames").Change("   ");
        cut.Find("#contact-document-number").Change("   ");
        cut.Find("#email-0").Change("ana@example.com");
        cut.Find("form").Submit();

        Assert.Contains("Los nombres son obligatorios.", cut.Markup);
        Assert.Contains("Los apellidos son obligatorios.", cut.Markup);
        Assert.Contains("El número de documento es obligatorio.", cut.Markup);
        Assert.Empty(_repository.Contacts);
    }

    [Fact]
    public void Invalid_dni_is_rejected_before_uploading_the_photo()
    {
        var cut = Render<ContactForm>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));

        var input = cut.FindComponent<InputFile>();
        input.UploadFiles(InputFileContent.CreateFromText("fake-image", "foto.png", null, "image/png"));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("img")));

        cut.Find("#contact-names").Change("Ana");
        cut.Find("#contact-surnames").Change("Pérez");
        cut.Find("#contact-document-number").Change("1234ABCD");
        cut.Find("#email-0").Change("ana@example.com");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() =>
            Assert.Contains("El DNI debe tener exactamente 8 dígitos.", cut.Markup));
        Assert.Empty(_repository.Contacts);
        Assert.Equal(0, _photoStorage.CallCount);
    }

    [Fact]
    public void Invalid_foreigner_card_is_rejected()
    {
        var cut = Render<ContactForm>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));

        cut.Find("#contact-names").Change("Ana");
        cut.Find("#contact-surnames").Change("Pérez");
        cut.Find("#contact-document-type").Change(nameof(DocumentType.ForeignerCard));
        cut.Find("#contact-document-number").Change("AB12");
        cut.Find("#email-0").Change("ana@example.com");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Contains(
            "El Carnet de Extranjería debe tener entre 9 y 12 caracteres alfanuméricos.",
            cut.Markup));
        Assert.Empty(_repository.Contacts);
    }

    [Fact]
    public void Document_longer_than_twelve_characters_is_rejected()
    {
        var cut = Render<ContactForm>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));

        cut.Find("#contact-names").Change("Ana");
        cut.Find("#contact-surnames").Change("Pérez");
        cut.Find("#contact-document-type").Change(nameof(DocumentType.ForeignerCard));
        cut.Find("#contact-document-number").Change("ABCDEFGHIJKLM");
        cut.Find("#email-0").Change("ana@example.com");
        cut.Find("form").Submit();

        Assert.Contains("El documento no puede superar los 12 caracteres.", cut.Markup);
        Assert.Empty(_repository.Contacts);
    }

    [Fact]
    public void Invalid_email_is_rejected()
    {
        var cut = Render<ContactForm>();

        FillRequiredFields(cut, "12345678");
        cut.Find("#email-0").Change("no-es-email");
        cut.Find("#phone-0").Change(string.Empty);
        cut.Find("form").Submit();

        cut.WaitForAssertion(() =>
            Assert.Contains("El correo electrónico no es válido.", cut.Markup));
        Assert.Empty(_repository.Contacts);
    }

    [Fact]
    public void Blank_channel_rows_are_ignored()
    {
        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));
        cut.Find("#contact-names").Change("Ana");
        cut.Find("#contact-surnames").Change("Pérez");
        cut.Find("#contact-document-number").Change("12345678");
        cut.Find("#phone-0").Change("   ");
        cut.Find("#email-0").Change("ana@example.com");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));
        Assert.Empty(_repository.Contacts[0].Phones);
        Assert.Single(_repository.Contacts[0].Emails);
    }

    [Fact]
    public void Trims_names_and_normalizes_email_and_foreigner_card()
    {
        var cut = Render<ContactForm>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));
        cut.Find("#contact-names").Change("  Ana  ");
        cut.Find("#contact-surnames").Change("  Pérez  ");
        cut.Find("#contact-document-type").Change(nameof(DocumentType.ForeignerCard));
        cut.Find("#contact-document-number").Change("ab1234567");
        cut.Find("#phone-0").Change("987654321");
        cut.Find("#email-0").Change("  ANA@EXAMPLE.COM  ");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_repository.Contacts));

        var contact = Assert.Single(_repository.Contacts);
        Assert.Equal("Ana", contact.Names);
        Assert.Equal("Pérez", contact.Surnames);
        Assert.Equal("AB1234567", contact.Document.Number);
        Assert.Equal("ana@example.com", Assert.Single(contact.Emails).Value);
        Assert.Equal("+51987654321", Assert.Single(contact.Phones).Value);
    }

    [Fact]
    public void Empty_photo_file_is_rejected()
    {
        var cut = Render<ContactForm>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));

        var input = cut.FindComponent<InputFile>();
        input.UploadFiles(InputFileContent.CreateFromText(string.Empty, "vacia.png", null, "image/png"));

        cut.WaitForAssertion(() =>
            Assert.Contains("El archivo de la foto está vacío.", cut.Markup));
        Assert.Equal(0, _photoStorage.CallCount);
    }

    [Theory]
    [InlineData("ABCDE")]
    [InlineData("+51ABC")]
    public void Invalid_phone_text_is_rejected(string phone)
    {
        var cut = Render<ContactForm>();

        FillRequiredFields(cut, "12345678");
        cut.Find("#phone-0").Change(phone);
        cut.Find("form").Submit();

        cut.WaitForAssertion(() =>
            Assert.Contains("no es válido para Perú", cut.Markup));
        Assert.Empty(_repository.Contacts);
    }

    private static void FillRequiredFields(IRenderedComponent<ContactForm> cut, string documentNumber)
    {
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("#contact-names")));
        cut.Find("#contact-names").Change("Ana");
        cut.Find("#contact-surnames").Change("Pérez");
        cut.Find("#contact-document-number").Change(documentNumber);
        cut.Find("#phone-0").Change("987654321");
        cut.Find("#email-0").Change("ana@example.com");
    }

    private static Contact NewContact(string names, string surnames, string document, ContactType type)
    {
        return Contact.Create(
            Guid.NewGuid(),
            names,
            surnames,
            ContactDocument.Create(DocumentType.Dni, document),
            ["+51987654321"],
            [$"{names.ToLowerInvariant()}@example.com"],
            null,
            type);
    }
}
