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
    public void Allows_contact_without_phones()
    {
        var contact = Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            [],
            ["ana@example.com"],
            null,
            ContactType.Client);

        Assert.Empty(contact.Phones);
    }

    [Fact]
    public void Ignores_blank_phone_entries()
    {
        var contact = Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["", "  ", "+51987654321"],
            ["ana@example.com"],
            null,
            ContactType.Client);

        Assert.Equal("+51987654321", Assert.Single(contact.Phones).Value);
    }

    [Fact]
    public void Allows_contact_without_emails()
    {
        var contact = Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            [],
            null,
            ContactType.Client);

        Assert.Empty(contact.Emails);
    }

    [Fact]
    public void Ignores_blank_email_entries()
    {
        var contact = Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["", "ana@example.com"],
            null,
            ContactType.Client);

        Assert.Equal("ana@example.com", Assert.Single(contact.Emails).Value);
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

    [Fact]
    public void Create_records_creation_audit()
    {
        var contact = CreateContact();

        Assert.Null(contact.CreatedBy.UserId);
        Assert.Null(contact.CreatedBy.UserName);
        Assert.NotEqual(default, contact.CreatedBy.At);
        Assert.Null(contact.UpdatedBy);
    }

    [Fact]
    public void Create_keeps_explicit_audit()
    {
        var createdAt = DateTimeOffset.UtcNow.AddDays(-1);
        var updatedAt = DateTimeOffset.UtcNow;
        var createdBy = new ContactAudit(Guid.NewGuid(), "  Creador HNC  ", createdAt);
        var updatedBy = new ContactAudit(Guid.NewGuid(), "Editor HNC", updatedAt);

        var contact = Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com"],
            null,
            ContactType.Client,
            createdBy,
            updatedBy);

        Assert.Equal("Creador HNC", contact.CreatedBy.UserName);
        Assert.Equal(createdAt, contact.CreatedBy.At);
        Assert.Equal("Editor HNC", contact.UpdatedBy!.UserName);
        Assert.Equal(updatedAt, contact.UpdatedBy.At);
    }

    [Fact]
    public void Update_records_last_update_audit()
    {
        var contact = CreateContact();
        var editorId = Guid.NewGuid();

        contact.Update(
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com"],
            null,
            new ContactAudit(editorId, "Editor HNC", DateTimeOffset.UtcNow));

        Assert.Equal(editorId, contact.UpdatedBy!.UserId);
        Assert.Equal("Editor HNC", contact.UpdatedBy.UserName);
        Assert.NotEqual(default, contact.UpdatedBy.At);
        Assert.Null(contact.CreatedBy.UserId);
    }

    [Fact]
    public void Audit_user_name_cannot_exceed_150_characters()
    {
        Assert.Throws<ContactValidationException>(() => Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com"],
            null,
            ContactType.Client,
            new ContactAudit(Guid.NewGuid(), new string('A', 151), DateTimeOffset.UtcNow)));
    }

    [Fact]
    public void Rejects_contact_without_phones_and_emails()
    {
        Assert.Throws<ContactValidationException>(() => Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            [],
            [],
            null,
            ContactType.Client));
    }

    [Fact]
    public void Rejects_update_that_removes_phones_and_emails()
    {
        var contact = CreateContact();

        Assert.Throws<ContactValidationException>(() => contact.Update(
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            [],
            [],
            null));

        Assert.Single(contact.Phones);
        Assert.Single(contact.Emails);
    }

    [Fact]
    public void Rehydrate_allows_legacy_contact_without_channels()
    {
        var contact = Contact.Rehydrate(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            [],
            [],
            null,
            ContactType.Client);

        Assert.Empty(contact.Phones);
        Assert.Empty(contact.Emails);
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
