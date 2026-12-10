using HNCApp.Domain.Contacts;
using HNCApp.Infrastructure.Persistence;
using HNCApp.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Infrastructure.Tests;

public sealed class ContactRepositoryTests : IAsyncLifetime
{
    private ServiceProvider _provider = null!;
    private AppDbContext _dbContext = null!;
    private ContactRepository _repository = null!;

    public Task InitializeAsync()
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options =>
            options.UseInMemoryDatabase($"hncapp-contacts-{Guid.NewGuid()}"));

        _provider = services.BuildServiceProvider();
        _dbContext = _provider.GetRequiredService<AppDbContext>();
        _repository = new ContactRepository(_dbContext);

        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task AddAsync_persists_contact_with_children()
    {
        var contact = NewContact("12345678");

        await _repository.AddAsync(contact);

        var stored = await _repository.GetByIdAsync(contact.Id);

        Assert.NotNull(stored);
        Assert.Equal(contact.Id, stored.Id);
        Assert.Equal("Ana", stored.Names);
        Assert.Equal("Pérez", stored.Surnames);
        Assert.Equal(DocumentType.Dni, stored.Document.Type);
        Assert.Equal("12345678", stored.Document.Number);
        Assert.Equal(ContactType.Client, stored.Type);
        Assert.Equal("https://example.com/ana.jpg", stored.PhotoUrl);
        Assert.Equal(["+51987654321"], stored.Phones.Select(phone => phone.Value));
        Assert.Equal(["ana@example.com"], stored.Emails.Select(email => email.Value));
    }

    [Fact]
    public async Task AddAsync_persists_contact_without_photo()
    {
        var contact = NewContact("12345678", photoUrl: null);

        await _repository.AddAsync(contact);

        var stored = await _repository.GetByIdAsync(contact.Id);

        Assert.NotNull(stored);
        Assert.Null(stored.PhotoUrl);
    }

    [Fact]
    public async Task GetByIdAsync_returns_null_for_missing_contact()
    {
        Assert.Null(await _repository.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ListAsync_returns_all_contacts()
    {
        await _repository.AddAsync(NewContact("12345678", "Ana"));
        await _repository.AddAsync(NewContact(
            "87654321",
            "Luis",
            surnames: "Torres",
            type: ContactType.Supplier,
            email: "luis@example.com"));

        var contacts = await _repository.ListAsync();

        Assert.Equal(2, contacts.Count);
        Assert.Contains(contacts, contact => contact.Names == "Ana" && contact.Type == ContactType.Client);
        Assert.Contains(contacts, contact => contact.Names == "Luis" && contact.Type == ContactType.Supplier);
    }

    [Fact]
    public async Task ExistsByDocumentAsync_detects_duplicates_and_excludes_current_contact()
    {
        var contact = NewContact("12345678");
        await _repository.AddAsync(contact);

        var document = ContactDocument.Create(DocumentType.Dni, "12345678");
        var otherDocument = ContactDocument.Create(DocumentType.Dni, "87654321");

        Assert.True(await _repository.ExistsByDocumentAsync(document));
        Assert.False(await _repository.ExistsByDocumentAsync(otherDocument));
        Assert.False(await _repository.ExistsByDocumentAsync(document, contact.Id));
    }

    [Fact]
    public async Task ExistsByDocumentAsync_compares_document_type_and_number()
    {
        await _repository.AddAsync(NewContact("12345678"));

        var foreignerCard = ContactDocument.Create(DocumentType.ForeignerCard, "ABC123456");

        Assert.False(await _repository.ExistsByDocumentAsync(foreignerCard));
    }

    [Fact]
    public async Task UpdateAsync_persists_details_and_replaces_children()
    {
        var contact = NewContact("12345678");
        await _repository.AddAsync(contact);

        var stored = await _repository.GetByIdAsync(contact.Id);
        stored!.Update(
            "Ana María",
            "Pérez Gómez",
            ContactDocument.Create(DocumentType.ForeignerCard, "abc123456"),
            ["+51912345678", "+12025550123"],
            ["nueva@example.com", "otra@example.com"],
            "https://example.com/nueva.jpg");
        stored.ChangeType(ContactType.Supplier);

        await _repository.UpdateAsync(stored);

        var updated = await _repository.GetByIdAsync(contact.Id);

        Assert.NotNull(updated);
        Assert.Equal("Ana María", updated.Names);
        Assert.Equal("Pérez Gómez", updated.Surnames);
        Assert.Equal(DocumentType.ForeignerCard, updated.Document.Type);
        Assert.Equal("ABC123456", updated.Document.Number);
        Assert.Equal(ContactType.Supplier, updated.Type);
        Assert.Equal("https://example.com/nueva.jpg", updated.PhotoUrl);
        Assert.Equal(
            ["+12025550123", "+51912345678"],
            updated.Phones.Select(phone => phone.Value).Order());
        Assert.Equal(
            ["nueva@example.com", "otra@example.com"],
            updated.Emails.Select(email => email.Value).Order());
    }

    [Fact]
    public async Task DeleteAsync_removes_contact_and_children()
    {
        var contact = NewContact("12345678");
        await _repository.AddAsync(contact);

        var stored = await _repository.GetByIdAsync(contact.Id);
        await _repository.DeleteAsync(stored!);

        Assert.Null(await _repository.GetByIdAsync(contact.Id));
        Assert.Empty(await _repository.ListAsync());
    }

    [Fact]
    public async Task DeleteAsync_is_idempotent_for_missing_contact()
    {
        await _repository.DeleteAsync(NewContact("12345678"));

        Assert.Empty(await _repository.ListAsync());
    }

    [Fact]
    public async Task Audit_fields_are_roundtripped_and_creator_is_preserved()
    {
        var createdBy = new ContactAudit(Guid.NewGuid(), "Creador HNC", DateTimeOffset.UtcNow.AddHours(-2));
        var contact = Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com"],
            null,
            ContactType.Client,
            createdBy);

        await _repository.AddAsync(contact);

        var stored = await _repository.GetByIdAsync(contact.Id);

        Assert.NotNull(stored);
        Assert.Equal("Creador HNC", stored.CreatedBy.UserName);
        Assert.Equal(createdBy.UserId, stored.CreatedBy.UserId);
        Assert.Equal(createdBy.At, stored.CreatedBy.At);
        Assert.Null(stored.UpdatedBy);

        var editor = new ContactAudit(Guid.NewGuid(), "Editor HNC", DateTimeOffset.UtcNow);
        stored.Update(
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, "12345678"),
            ["+51987654321"],
            ["ana@example.com"],
            null,
            editor);

        await _repository.UpdateAsync(stored);

        var updated = await _repository.GetByIdAsync(contact.Id);

        Assert.NotNull(updated);
        Assert.Equal("Creador HNC", updated.CreatedBy.UserName);
        Assert.Equal("Editor HNC", updated.UpdatedBy!.UserName);
        Assert.Equal(editor.UserId, updated.UpdatedBy.UserId);
        Assert.Equal(editor.At, updated.UpdatedBy.At);
    }

    [Fact]
    public async Task GetByIdAsync_rehydrates_legacy_contact_without_channels()
    {
        var record = new HNCApp.Infrastructure.Persistence.Entities.ContactRecord
        {
            Id = Guid.NewGuid(),
            Names = "Legacy",
            Surnames = "Contact",
            DocumentType = DocumentType.Dni,
            DocumentNumber = "11111111",
            Type = ContactType.Client,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.Contacts.Add(record);
        await _dbContext.SaveChangesAsync();

        var contact = await _repository.GetByIdAsync(record.Id);

        Assert.NotNull(contact);
        Assert.Empty(contact.Phones);
        Assert.Empty(contact.Emails);
    }

    private static Contact NewContact(
        string documentNumber,
        string names = "Ana",
        string surnames = "Pérez",
        ContactType type = ContactType.Client,
        string email = "ana@example.com",
        string? photoUrl = "https://example.com/ana.jpg")
    {
        return Contact.Create(
            Guid.NewGuid(),
            names,
            surnames,
            ContactDocument.Create(DocumentType.Dni, documentNumber),
            ["+51987654321"],
            [email],
            photoUrl,
            type);
    }
}
