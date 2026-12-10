using HNCApp.Domain.Contacts;

namespace HNCApp.Domain.Tests.Contacts;

public sealed class ContactTests
{
    [Fact]
    public void Creates_contact_with_required_data()
    {
        var contact = CreateContact();

        Assert.Equal("Ana", contact.Names);
        Assert.Equal("Pérez", contact.Surnames);
        Assert.Equal("12345678", contact.Document.Number);
        Assert.Single(contact.Phones);
        Assert.Single(contact.Emails);
        Assert.Equal(ContactType.Client, contact.Type);
    }

    [Fact]
    public void Requires_at_least_one_phone()
    {
        Assert.Throws<ContactValidationException>(() => Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            [],
            ["ana@example.com"],
            null,
            ContactType.Client));
    }

    [Fact]
    public void Requires_at_least_one_email()
    {
        Assert.Throws<ContactValidationException>(() => Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            [],
            null,
            ContactType.Client));
    }

    [Fact]
    public void Rejects_duplicate_phones()
    {
        Assert.Throws<ContactValidationException>(() => Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321", "+51987654321"],
            ["ana@example.com"],
            null,
            ContactType.Client));
    }

    [Fact]
    public void Rejects_duplicate_emails()
    {
        Assert.Throws<ContactValidationException>(() => Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com", "ANA@example.com"],
            null,
            ContactType.Client));
    }

    [Theory]
    [InlineData("foto.jpg")]
    [InlineData("ftp://example.com/foto.jpg")]
    [InlineData("")]
    public void Photo_must_be_http_url_or_null(string photoUrl)
    {
        if (string.IsNullOrWhiteSpace(photoUrl))
        {
            var contact = CreateContact(photoUrl: null);
            Assert.Null(contact.PhotoUrl);
            return;
        }

        Assert.Throws<ContactValidationException>(() => CreateContact(photoUrl: photoUrl));
    }

    [Fact]
    public void Update_changes_details_but_not_type()
    {
        var contact = CreateContact();

        contact.Update(
            "Ana María",
            "Pérez Gómez",
            ContactDocument.Create(DocumentType.Dni, "87654321"),
            ["+51912345678"],
            ["nueva@example.com"],
            "https://example.com/nueva.jpg");

        Assert.Equal("Ana María", contact.Names);
        Assert.Equal("Pérez Gómez", contact.Surnames);
        Assert.Equal("87654321", contact.Document.Number);
        Assert.Equal("+51912345678", contact.Phones[0].Value);
        Assert.Equal("nueva@example.com", contact.Emails[0].Value);
        Assert.Equal(ContactType.Client, contact.Type);
    }

    [Fact]
    public void Change_type_updates_type()
    {
        var contact = CreateContact();

        contact.ChangeType(ContactType.Supplier);

        Assert.Equal(ContactType.Supplier, contact.Type);
    }

    [Fact]
    public void Change_type_rejects_invalid_value()
    {
        var contact = CreateContact();

        Assert.Throws<ContactValidationException>(() => contact.ChangeType((ContactType)99));
    }

    private static Contact CreateContact(string? photoUrl = "https://example.com/ana.jpg")
    {
        return Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com"],
            photoUrl,
            ContactType.Client);
    }
}
