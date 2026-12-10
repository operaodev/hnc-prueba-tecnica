using HNCApp.Application.Abstractions;
using HNCApp.Application.Common.Exceptions;
using HNCApp.Application.Contacts;
using HNCApp.Application.Contacts.Models;
using HNCApp.Application.Users.Models;
using HNCApp.Domain.Contacts;
using HNCApp.Domain.Users;
using HNCApp.Infrastructure.Persistence;
using HNCApp.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Infrastructure.Tests;

public sealed class ContactUseCaseTests : IAsyncLifetime
{
    private static readonly Guid ActorId = Guid.NewGuid();

    private ServiceProvider _provider = null!;
    private ContactRepository _repository = null!;

    public Task InitializeAsync()
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options =>
            options.UseInMemoryDatabase($"hncapp-contact-use-cases-{Guid.NewGuid()}"));

        _provider = services.BuildServiceProvider();
        _repository = new ContactRepository(_provider.GetRequiredService<AppDbContext>());

        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task Administrator_creates_and_lists_contacts()
    {
        var service = CreateService(UserRoles.Administrator);

        var clientId = await service.CreateContactAsync(CreateRequest("12345678", ContactType.Client));
        var supplierId = await service.CreateContactAsync(CreateRequest(
            "87654321",
            ContactType.Supplier,
            "proveedor@example.com"));

        var contacts = await service.ListContactsAsync();

        Assert.Equal(2, contacts.Count);
        Assert.Contains(contacts, contact => contact.Id == clientId && contact.Type == ContactType.Client);
        Assert.Contains(contacts, contact => contact.Id == supplierId && contact.Type == ContactType.Supplier);
    }

    [Fact]
    public async Task GetContactByIdAsync_returns_persisted_details()
    {
        var service = CreateService(UserRoles.Administrator);
        var id = await service.CreateContactAsync(CreateRequest("12345678", ContactType.Client));

        var details = await service.GetContactByIdAsync(id);

        Assert.NotNull(details);
        Assert.Equal("Ana", details.Names);
        Assert.Equal("Pérez", details.Surnames);
        Assert.Equal("12345678", details.DocumentNumber);
        Assert.Equal(["+51987654321"], details.Phones);
        Assert.Equal(["ana@example.com"], details.Emails);
        Assert.Null(details.PhotoUrl);
    }

    [Fact]
    public async Task Duplicate_document_is_rejected_against_persisted_contacts()
    {
        var service = CreateService(UserRoles.Administrator);
        await service.CreateContactAsync(CreateRequest("12345678", ContactType.Client));

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateContactAsync(CreateRequest("12345678", ContactType.Client, "otro@example.com")));

        Assert.Single(await _repository.ListAsync());
    }

    [Fact]
    public async Task Employee_updates_persisted_client()
    {
        var administrator = CreateService(UserRoles.Administrator);
        var id = await administrator.CreateContactAsync(CreateRequest("12345678", ContactType.Client));

        var employee = CreateService(UserRoles.Employee);
        await employee.UpdateContactAsync(id, new UpdateContactRequest
        {
            Names = "Ana María",
            Surnames = "Pérez",
            DocumentType = DocumentType.Dni,
            DocumentNumber = "12345678",
            Phones = ["+51912345678"],
            Emails = ["ana@example.com"],
            PhotoUrl = "https://example.com/ana.jpg",
            Type = ContactType.Client
        });

        var stored = await _repository.GetByIdAsync(id);

        Assert.NotNull(stored);
        Assert.Equal("Ana María", stored.Names);
        Assert.Equal("+51912345678", Assert.Single(stored.Phones).Value);
        Assert.Equal("https://example.com/ana.jpg", stored.PhotoUrl);
    }

    [Fact]
    public async Task Employee_cannot_update_persisted_supplier()
    {
        var administrator = CreateService(UserRoles.Administrator);
        var id = await administrator.CreateContactAsync(CreateRequest("12345678", ContactType.Supplier));

        var employee = CreateService(UserRoles.Employee);

        await Assert.ThrowsAsync<ContactPolicyException>(() =>
            employee.UpdateContactAsync(id, new UpdateContactRequest
            {
                Names = "Ana María",
                Surnames = "Pérez",
                DocumentType = DocumentType.Dni,
                DocumentNumber = "12345678",
                Phones = ["+51912345678"],
                Emails = ["ana@example.com"],
                Type = ContactType.Supplier
            }));

        var stored = await _repository.GetByIdAsync(id);
        Assert.Equal("Ana", stored!.Names);
    }

    [Fact]
    public async Task Employee_deletes_persisted_client()
    {
        var administrator = CreateService(UserRoles.Administrator);
        var id = await administrator.CreateContactAsync(CreateRequest("12345678", ContactType.Client));

        var employee = CreateService(UserRoles.Employee);
        await employee.DeleteContactAsync(id);

        Assert.Null(await _repository.GetByIdAsync(id));
    }

    private ContactService CreateService(string role)
    {
        var actor = new CurrentUserInfo(ActorId, "Actor", "actor@example.com", [role]);
        return new ContactService(_repository, new FakeCurrentUser(actor));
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

    private sealed class FakeCurrentUser(CurrentUserInfo info) : ICurrentUser
    {
        public Task<CurrentUserInfo> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(info);
    }
}
