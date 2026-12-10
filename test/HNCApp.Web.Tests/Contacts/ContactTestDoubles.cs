using HNCApp.Application.Abstractions;
using HNCApp.Application.Users.Models;
using HNCApp.Domain.Contacts;

namespace HNCApp.Web.Tests;

internal sealed class FakeContactRepository : IContactRepository
{
    public List<Contact> Contacts { get; } = [];

    public Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Contacts.SingleOrDefault(contact => contact.Id == id));

    public Task<IReadOnlyList<Contact>> ListAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Contact>>(Contacts.ToList());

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

internal sealed class FakeCurrentUser(IEnumerable<string> roles) : ICurrentUser
{
    public List<string> Roles { get; } = roles.ToList();

    public Task<CurrentUserInfo> GetAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new CurrentUserInfo(
            Guid.NewGuid(),
            "Actor",
            "actor@example.com",
            Roles));
}

internal sealed class FakePhotoStorage : IContactPhotoStorage
{
    public const string UploadedUrl = "https://res.cloudinary.com/demo/image/upload/foto.jpg";

    public int CallCount { get; private set; }

    public string? LastFileName { get; private set; }

    public string? LastContentType { get; private set; }

    public Task<string> UploadAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        CallCount++;
        LastFileName = fileName;
        LastContentType = contentType;

        return Task.FromResult(UploadedUrl);
    }
}
