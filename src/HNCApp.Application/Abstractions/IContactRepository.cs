using HNCApp.Domain.Contacts;

namespace HNCApp.Application.Abstractions;

public interface IContactRepository
{
    Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Contact>> ListAsync(CancellationToken cancellationToken = default);

    Task<bool> ExistsByDocumentAsync(
        ContactDocument document,
        Guid? excludeContactId = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(Contact contact, CancellationToken cancellationToken = default);

    Task UpdateAsync(Contact contact, CancellationToken cancellationToken = default);

    Task DeleteAsync(Contact contact, CancellationToken cancellationToken = default);
}
