using HNCApp.Application.Abstractions;
using HNCApp.Application.Common.Exceptions;
using HNCApp.Application.Contacts;
using HNCApp.Application.Contacts.Models;
using HNCApp.Application.Users.Models;
using HNCApp.Domain.Contacts;
using HNCApp.Domain.Users;

namespace HNCApp.Application.Tests.Contacts;

public sealed class ContactServiceTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Administrator_can_create_client_and_supplier()
    {
        var repository = new FakeContactRepository();
        var service = CreateService(UserRoles.Administrator, repository);

        await service.CreateContactAsync(CreateRequest("12345678", ContactType.Client));
        await service.CreateContactAsync(CreateRequest("87654321", ContactType.Supplier, "proveedor@example.com"));

        Assert.Equal(2, repository.Contacts.Count);
        Assert.Contains(repository.Contacts, contact => contact.Type == ContactType.Client);
        Assert.Contains(repository.Contacts, contact => contact.Type == ContactType.Supplier);
    }

    [Fact]
    public async Task Employee_can_create_client()
    {
        var repository = new FakeContactRepository();
        var service = CreateService(UserRoles.Employee, repository);

        var id = await service.CreateContactAsync(CreateRequest("12345678", ContactType.Client));

        var contact = Assert.Single(repository.Contacts);
        Assert.Equal(id, contact.Id);
        Assert.Equal(ContactType.Client, contact.Type);
    }

    [Fact]
    public async Task Employee_cannot_create_supplier()
    {
        var repository = new FakeContactRepository();
        var service = CreateService(UserRoles.Employee, repository);

        await Assert.ThrowsAsync<ContactPolicyException>(
            () => service.CreateContactAsync(CreateRequest("12345678", ContactType.Supplier)));

        Assert.Empty(repository.Contacts);
    }

    [Fact]
    public async Task Duplicate_document_is_rejected()
    {
        var repository = new FakeContactRepository();
        var service = CreateService(UserRoles.Administrator, repository);
        await service.CreateContactAsync(CreateRequest("12345678", ContactType.Client));

        await Assert.ThrowsAsync<ValidationException>(
            () => service.CreateContactAsync(CreateRequest("12345678", ContactType.Client, "otro@example.com")));
    }

    [Fact]
    public async Task Employee_can_edit_client()
    {
        var repository = new FakeContactRepository();
        var contact = NewContact("12345678", ContactType.Client);
        repository.Contacts.Add(contact);
        var service = CreateService(UserRoles.Employee, repository);

        await service.UpdateContactAsync(contact.Id, UpdateRequest("12345678", ContactType.Client, "Ana María"));

        Assert.Equal("Ana María", contact.Names);
    }

    [Fact]
    public async Task Employee_cannot_edit_supplier()
    {
        var repository = new FakeContactRepository();
        var contact = NewContact("12345678", ContactType.Supplier);
        repository.Contacts.Add(contact);
        var service = CreateService(UserRoles.Employee, repository);

        await Assert.ThrowsAsync<ContactPolicyException>(
            () => service.UpdateContactAsync(contact.Id, UpdateRequest("12345678", ContactType.Supplier)));
    }

    [Fact]
    public async Task Employee_cannot_change_client_to_supplier()
    {
        var repository = new FakeContactRepository();
        var contact = NewContact("12345678", ContactType.Client);
        repository.Contacts.Add(contact);
        var service = CreateService(UserRoles.Employee, repository);

        await Assert.ThrowsAsync<ContactPolicyException>(
            () => service.UpdateContactAsync(contact.Id, UpdateRequest("12345678", ContactType.Supplier)));

        Assert.Equal(ContactType.Client, contact.Type);
    }

    [Fact]
    public async Task Administrator_can_change_contact_type()
    {
        var repository = new FakeContactRepository();
        var contact = NewContact("12345678", ContactType.Client);
        repository.Contacts.Add(contact);
        var service = CreateService(UserRoles.Administrator, repository);

        await service.UpdateContactAsync(contact.Id, UpdateRequest("12345678", ContactType.Supplier));

        Assert.Equal(ContactType.Supplier, contact.Type);
    }

    [Fact]
    public async Task Employee_can_delete_client()
    {
        var repository = new FakeContactRepository();
        var contact = NewContact("12345678", ContactType.Client);
        repository.Contacts.Add(contact);
        var service = CreateService(UserRoles.Employee, repository);

        await service.DeleteContactAsync(contact.Id);

        Assert.Empty(repository.Contacts);
    }

    [Fact]
    public async Task Employee_cannot_delete_supplier()
    {
        var repository = new FakeContactRepository();
        var contact = NewContact("12345678", ContactType.Supplier);
        repository.Contacts.Add(contact);
        var service = CreateService(UserRoles.Employee, repository);

        await Assert.ThrowsAsync<ContactPolicyException>(() => service.DeleteContactAsync(contact.Id));

        Assert.Single(repository.Contacts);
    }

    [Theory]
    [InlineData(UserRoles.Administrator)]
    [InlineData(UserRoles.Supervisor)]
    [InlineData(UserRoles.Employee)]
    public async Task All_roles_can_list_and_get_contacts(string role)
    {
        var repository = new FakeContactRepository();
        var contact = NewContact("12345678", ContactType.Supplier);
        repository.Contacts.Add(contact);
        var service = CreateService(role, repository);

        var list = await service.ListContactsAsync();
        var details = await service.GetContactByIdAsync(contact.Id);

        Assert.Single(list);
        Assert.NotNull(details);
        Assert.Equal(contact.Id, details!.Id);
    }

    [Fact]
    public async Task Missing_contact_returns_null()
    {
        var service = CreateService(UserRoles.Employee, new FakeContactRepository());

        Assert.Null(await service.GetContactByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Update_rejects_document_used_by_another_contact()
    {
        var repository = new FakeContactRepository();
        var first = NewContact("12345678", ContactType.Client);
        var second = NewContact("87654321", ContactType.Client);
        repository.Contacts.AddRange([first, second]);
        var service = CreateService(UserRoles.Administrator, repository);

        await Assert.ThrowsAsync<ValidationException>(
            () => service.UpdateContactAsync(second.Id, UpdateRequest("12345678", ContactType.Client)));
    }

    [Fact]
    public async Task Invalid_document_throws_domain_validation_error()
    {
        var service = CreateService(UserRoles.Employee, new FakeContactRepository());

        await Assert.ThrowsAsync<ContactValidationException>(
            () => service.CreateContactAsync(CreateRequest("123", ContactType.Client)));
    }

    [Fact]
    public async Task Create_records_actor_as_creator()
    {
        var repository = new FakeContactRepository();
        var service = CreateService(UserRoles.Employee, repository);

        var id = await service.CreateContactAsync(CreateRequest("12345678", ContactType.Client));

        var contact = Assert.Single(repository.Contacts);
        Assert.Equal(id, contact.Id);
        Assert.Equal(ActorId, contact.CreatedBy.UserId);
        Assert.Equal("Actor", contact.CreatedBy.UserName);
        Assert.Null(contact.UpdatedBy);
    }

    [Fact]
    public async Task Update_records_actor_as_last_editor()
    {
        var repository = new FakeContactRepository();
        var contact = NewContact("12345678", ContactType.Client);
        repository.Contacts.Add(contact);
        var service = CreateService(UserRoles.Employee, repository);

        await service.UpdateContactAsync(contact.Id, UpdateRequest("12345678", ContactType.Client));

        Assert.Equal(ActorId, contact.UpdatedBy!.UserId);
        Assert.Equal("Actor", contact.UpdatedBy.UserName);
        Assert.NotEqual(default, contact.UpdatedBy.At);
        Assert.Null(contact.CreatedBy.UserId);
    }

    [Fact]
    public async Task List_and_details_include_audit_information()
    {
        var repository = new FakeContactRepository();
        var service = CreateService(UserRoles.Administrator, repository);
        var id = await service.CreateContactAsync(CreateRequest("12345678", ContactType.Client));

        var listItem = Assert.Single(await service.ListContactsAsync());
        var details = await service.GetContactByIdAsync(id);

        Assert.Equal("Actor", listItem.CreatedByName);
        Assert.NotEqual(default, listItem.CreatedAt);
        Assert.Null(listItem.UpdatedAt);

        Assert.NotNull(details);
        Assert.Equal(ActorId, details.CreatedByUserId);
        Assert.Equal("Actor", details.CreatedByName);
        Assert.NotEqual(default, details.CreatedAt);
        Assert.Null(details.UpdatedAt);
    }

    [Fact]
    public async Task Rejects_contact_without_phones_and_emails()
    {
        var repository = new FakeContactRepository();
        var service = CreateService(UserRoles.Employee, repository);
        var request = CreateRequest("12345678", ContactType.Client);
        request.Phones = [];
        request.Emails = [];

        await Assert.ThrowsAsync<ContactValidationException>(
            () => service.CreateContactAsync(request));

        Assert.Empty(repository.Contacts);
    }

    private static ContactService CreateService(string role, FakeContactRepository repository)
    {
        var currentUser = new CurrentUserInfo(ActorId, "Actor", "actor@example.com", [role]);
        return new ContactService(repository, new FakeCurrentUser(currentUser));
    }

    private static CreateContactRequest CreateRequest(
        string documentNumber,
        ContactType type,
        string email = "ana@example.com")
    {
        return new CreateContactRequest
        {
            Names = "Ana",
            Surnames = "Pérez",
            DocumentType = DocumentType.Dni,
            DocumentNumber = documentNumber,
            Phones = ["+51987654321"],
            Emails = [email],
            PhotoUrl = null,
            Type = type
        };
    }

    private static UpdateContactRequest UpdateRequest(
        string documentNumber,
        ContactType type,
        string names = "Ana")
    {
        return new UpdateContactRequest
        {
            Names = names,
            Surnames = "Pérez",
            DocumentType = DocumentType.Dni,
            DocumentNumber = documentNumber,
            Phones = ["+51987654321"],
            Emails = ["ana@example.com"],
            PhotoUrl = null,
            Type = type
        };
    }

    private static Contact NewContact(string documentNumber, ContactType type)
    {
        return Contact.Create(
            Guid.NewGuid(),
            "Ana",
            "Pérez",
            ContactDocument.Create(DocumentType.Dni, documentNumber),
            ["+51987654321"],
            [$"ana.{documentNumber}@example.com"],
            null,
            type);
    }

    private sealed class FakeCurrentUser(CurrentUserInfo info) : ICurrentUser
    {
        public Task<CurrentUserInfo> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(info);
    }

    private sealed class FakeContactRepository : IContactRepository
    {
        public List<Contact> Contacts { get; } = [];

        public Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Contacts.SingleOrDefault(contact => contact.Id == id));

        public Task<IReadOnlyList<Contact>> ListAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Contact>>(Contacts);

        public Task<bool> ExistsByDocumentAsync(
            ContactDocument document,
            Guid? excludeContactId = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Contacts.Any(contact =>
                contact.Document == document
                && contact.Id != excludeContactId));

        public Task AddAsync(Contact contact, CancellationToken cancellationToken = default)
        {
            Contacts.Add(contact);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Contact contact, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task DeleteAsync(Contact contact, CancellationToken cancellationToken = default)
        {
            Contacts.Remove(contact);
            return Task.CompletedTask;
        }
    }
}
