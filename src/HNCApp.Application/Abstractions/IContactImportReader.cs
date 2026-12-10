using HNCApp.Application.Contacts.Import;

namespace HNCApp.Application.Abstractions;

public interface IContactImportReader
{
    Task<IReadOnlyList<ContactImportRawRow>> ReadAsync(
        Stream content,
        ContactImportFormat format,
        CancellationToken cancellationToken = default);
}
