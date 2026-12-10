using Bunit;
using HNCApp.Application.Abstractions;
using HNCApp.Application.Contacts;
using HNCApp.Domain.Contacts;
using HNCApp.Domain.Users;
using HNCApp.Web.Components.Pages.Contacts;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Web.Tests;

public sealed class ContactViewTests : BunitContext
{
    private readonly FakeContactRepository _repository = new();
    private readonly FakeCurrentUser _currentUser = new([UserRoles.Administrator]);

    public ContactViewTests()
    {
        Services.AddSingleton<IContactRepository>(_repository);
        Services.AddSingleton<ICurrentUser>(_currentUser);
        Services.AddSingleton<IContactPhotoStorage, FakePhotoStorage>();
        Services.AddSingleton<ContactService>();
    }

    [Fact]
    public void Administrator_sees_contact_details_and_edit_action()
    {
        var contact = NewContact(
            "Ana",
            "Pérez",
            "12345678",
            ContactType.Client,
            ["+51987654321"],
            ["ana@example.com"]);

        _repository.Contacts.Add(contact);

        var cut = Render<ContactView>(parameters => parameters.Add(component => component.Id, contact.Id));

        cut.WaitForAssertion(() => Assert.Contains("Ana Pérez", cut.Markup));
        Assert.Contains("12345678", cut.Markup);
        Assert.Contains("+51987654321", cut.Markup);
        Assert.Contains("ana@example.com", cut.Markup);
        Assert.Contains("Creado por", cut.Markup);
        Assert.NotNull(cut.Find("a[href$='/edit']"));

        var whatsApp = cut.Find("a[href^='https://wa.me/']");
        Assert.Equal("https://wa.me/51987654321", whatsApp.GetAttribute("href"));
        Assert.Equal("_blank", whatsApp.GetAttribute("target"));
        Assert.Equal(string.Empty, whatsApp.TextContent.Trim());
        Assert.NotNull(whatsApp.QuerySelector("svg"));
        Assert.Equal("+51987654321", cut.Find(".contact-phone").TextContent);
    }

    [Fact]
    public void Employee_sees_supplier_as_read_only_without_edit_action()
    {
        _currentUser.Roles.Clear();
        _currentUser.Roles.Add(UserRoles.Employee);

        var supplier = NewContact(
            "Luis",
            "Torres",
            "87654321",
            ContactType.Supplier,
            ["+51912345678"],
            ["luis@example.com"]);

        _repository.Contacts.Add(supplier);

        var cut = Render<ContactView>(parameters => parameters.Add(component => component.Id, supplier.Id));

        cut.WaitForAssertion(() => Assert.Contains("Luis Torres", cut.Markup));
        Assert.Empty(cut.FindAll("a[href$='/edit']"));
        Assert.Contains("Solo lectura", cut.Markup);
    }

    [Fact]
    public void Missing_contact_shows_not_found_message()
    {
        var cut = Render<ContactView>(parameters =>
            parameters.Add(component => component.Id, Guid.NewGuid()));

        cut.WaitForAssertion(() => Assert.Contains("El contacto no existe", cut.Markup));
        Assert.Empty(cut.FindAll("a[href$='/edit']"));
    }

    private static Contact NewContact(
        string names,
        string surnames,
        string document,
        ContactType type,
        IReadOnlyList<string> phones,
        IReadOnlyList<string> emails)
    {
        return Contact.Create(
            Guid.NewGuid(),
            names,
            surnames,
            ContactDocument.Create(DocumentType.Dni, document),
            phones,
            emails,
            null,
            type,
            new ContactAudit(Guid.NewGuid(), "Creador HNC", DateTimeOffset.UtcNow));
    }
}
