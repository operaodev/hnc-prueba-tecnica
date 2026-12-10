using Bunit;
using HNCApp.Application.Abstractions;
using HNCApp.Application.Contacts;
using HNCApp.Domain.Contacts;
using HNCApp.Domain.Users;
using HNCApp.Web.Components.Pages.Contacts;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Web.Tests;

public sealed class ContactsPageTests : BunitContext
{
    private readonly FakeContactRepository _repository = new();
    private readonly FakeCurrentUser _currentUser = new([UserRoles.Administrator]);

    public ContactsPageTests()
    {
        Services.AddSingleton<IContactRepository>(_repository);
        Services.AddSingleton<ICurrentUser>(_currentUser);
        Services.AddSingleton<IContactPhotoStorage, FakePhotoStorage>();
        Services.AddSingleton<ContactService>();
        Services.AddSingleton<ContactPhotoService>();

        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Administrator_sees_create_action_and_rows()
    {
        _repository.Contacts.Add(NewContact("Ana", "Pérez", "12345678", ContactType.Client));
        _repository.Contacts.Add(NewSupplier("Luis", "Torres", "87654321"));

        var cut = Render<Contacts>();

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("tbody tr").Count));

        Assert.NotNull(cut.Find("a[href='contacts/new']"));
        Assert.NotNull(cut.Find("a[href='contacts/import']"));
        Assert.Contains("Directorio", cut.Markup);
        Assert.All(cut.FindAll("tbody tr"), row =>
        {
            Assert.NotNull(row.QuerySelector("a[href$='/edit']"));
            Assert.NotNull(row.QuerySelector("button"));
        });
    }

    [Fact]
    public void Employee_only_manages_clients()
    {
        _currentUser.Roles.Clear();
        _currentUser.Roles.Add(UserRoles.Employee);

        _repository.Contacts.Add(NewContact("Ana", "Pérez", "12345678", ContactType.Client));
        _repository.Contacts.Add(NewSupplier("Luis", "Torres", "87654321"));

        var cut = Render<Contacts>();

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("tbody tr").Count));

        var clientRow = FindRow(cut.FindAll("tbody tr"), "Ana Pérez");
        var supplierRow = FindRow(cut.FindAll("tbody tr"), "Luis Torres");

        Assert.NotNull(clientRow.QuerySelector("a[href$='/edit']"));
        Assert.NotNull(clientRow.QuerySelector("button"));

        Assert.Null(supplierRow.QuerySelector("a[href$='/edit']"));
        Assert.Null(supplierRow.QuerySelector("button"));
        Assert.Contains("Solo lectura", supplierRow.TextContent);
        Assert.Empty(cut.FindAll("a[href='contacts/import']"));
    }

    [Fact]
    public void Shows_empty_state_without_contacts()
    {
        var cut = Render<Contacts>();

        cut.WaitForAssertion(() => Assert.Contains("Todavía no hay contactos", cut.Markup));
        Assert.Empty(cut.FindAll("tbody tr"));
        Assert.NotNull(cut.Find("a[href='contacts/import']"));
    }

    [Fact]
    public void Delete_asks_for_confirmation_and_removes_contact()
    {
        JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);

        var contact = NewContact("Ana", "Pérez", "12345678", ContactType.Client);
        _repository.Contacts.Add(contact);

        var cut = Render<Contacts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));

        FindRow(cut.FindAll("tbody tr"), "Ana Pérez").QuerySelector("button")!.Click();

        cut.WaitForAssertion(() => Assert.Empty(_repository.Contacts));
        cut.WaitForAssertion(() => Assert.Contains("Contacto eliminado.", cut.Markup));
    }

    [Fact]
    public void Delete_is_cancelled_when_confirmation_is_rejected()
    {
        JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);

        _repository.Contacts.Add(NewContact("Ana", "Pérez", "12345678", ContactType.Client));

        var cut = Render<Contacts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));

        FindRow(cut.FindAll("tbody tr"), "Ana Pérez").QuerySelector("button")!.Click();

        Assert.Single(_repository.Contacts);
    }

    [Fact]
    public void Shows_creator_and_update_audit()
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
            new ContactAudit(Guid.NewGuid(), "Creador HNC", DateTimeOffset.UtcNow.AddDays(-1)),
            new ContactAudit(Guid.NewGuid(), "Editor HNC", DateTimeOffset.UtcNow));

        _repository.Contacts.Add(contact);

        var cut = Render<Contacts>();

        cut.WaitForAssertion(() => Assert.Contains("Creado: Creador HNC", cut.Markup));
        Assert.Contains("Actualizado: Editor HNC", cut.Markup);
    }

    [Fact]
    public void Clicking_a_row_opens_the_contact_view()
    {
        var contact = NewContact("Ana", "Pérez", "12345678", ContactType.Client);
        _repository.Contacts.Add(contact);

        var cut = Render<Contacts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();

        cut.FindAll("tbody tr")[0].Click();

        Assert.EndsWith($"/contacts/{contact.Id}", navigation.Uri);
    }

    [Fact]
    public void Clicking_row_actions_does_not_open_the_contact_view()
    {
        var contact = NewContact("Ana", "Pérez", "12345678", ContactType.Client);
        _repository.Contacts.Add(contact);

        var cut = Render<Contacts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();

        cut.FindAll("tbody tr")[0].QuerySelector("button")!.Click();

        Assert.DoesNotContain(contact.Id.ToString(), navigation.Uri);
    }

    private static AngleSharp.Dom.IElement FindRow(
        IEnumerable<AngleSharp.Dom.IElement> rows,
        string text)
        => rows.Single(row => row.TextContent.Contains(text));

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

    private static Contact NewSupplier(string names, string surnames, string document)
        => NewContact(names, surnames, document, ContactType.Supplier);
}
