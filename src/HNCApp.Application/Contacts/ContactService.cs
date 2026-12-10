using HNCApp.Application.Abstractions;
using HNCApp.Application.Common.Exceptions;
using HNCApp.Application.Contacts.Models;
using HNCApp.Application.Users.Models;
using HNCApp.Domain.Contacts;

namespace HNCApp.Application.Contacts;

public sealed class ContactService(
    IContactRepository contactRepository,
    ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<ContactListItem>> ListContactsAsync(
        CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        ContactAccessPolicy.EnsureCanView(actor.Roles);

        var contacts = await contactRepository.ListAsync(cancellationToken);

        return contacts.Select(contact => new ContactListItem(
            contact.Id,
            contact.Names,
            contact.Surnames,
            contact.Document.Type,
            contact.Document.Number,
            contact.PhotoUrl,
            contact.Type,
            contact.CreatedBy.UserName,
            contact.CreatedBy.At,
            contact.UpdatedBy?.UserName,
            contact.UpdatedBy?.At)).ToList();
    }

    public async Task<ContactDetails?> GetContactByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        ContactAccessPolicy.EnsureCanView(actor.Roles);

        var contact = await contactRepository.GetByIdAsync(id, cancellationToken);
        return contact is null ? null : MapDetails(contact);
    }

    public async Task<Guid> CreateContactAsync(
        CreateContactRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        ContactAccessPolicy.EnsureCanCreate(actor.Roles, request.Type);

        var document = ContactDocument.Create(request.DocumentType, request.DocumentNumber);
        await EnsureDocumentIsAvailableAsync(document, null, cancellationToken);

        var contact = Contact.Create(
            Guid.NewGuid(),
            request.Names,
            request.Surnames,
            document,
            request.Phones,
            request.Emails,
            request.PhotoUrl,
            request.Type,
            BuildAudit(actor));

        await contactRepository.AddAsync(contact, cancellationToken);
        return contact.Id;
    }

    public async Task UpdateContactAsync(
        Guid id,
        UpdateContactRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        var contact = await contactRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new ValidationException("El contacto no existe.");

        ContactAccessPolicy.EnsureCanEdit(actor.Roles, contact.Type, request.Type);

        var document = ContactDocument.Create(request.DocumentType, request.DocumentNumber);
        await EnsureDocumentIsAvailableAsync(document, id, cancellationToken);

        contact.Update(
            request.Names,
            request.Surnames,
            document,
            request.Phones,
            request.Emails,
            request.PhotoUrl,
            BuildAudit(actor));

        if (contact.Type != request.Type)
        {
            ContactAccessPolicy.EnsureCanChangeType(actor.Roles);
            contact.ChangeType(request.Type);
        }

        await contactRepository.UpdateAsync(contact, cancellationToken);
    }

    public async Task DeleteContactAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        var contact = await contactRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new ValidationException("El contacto no existe.");

        ContactAccessPolicy.EnsureCanDelete(actor.Roles, contact.Type);
        await contactRepository.DeleteAsync(contact, cancellationToken);
    }

    private async Task EnsureDocumentIsAvailableAsync(
        ContactDocument document,
        Guid? excludeContactId,
        CancellationToken cancellationToken)
    {
        if (await contactRepository.ExistsByDocumentAsync(document, excludeContactId, cancellationToken))
        {
            throw new ValidationException("Ya existe un contacto con ese documento.");
        }
    }

    private static ContactAudit BuildAudit(CurrentUserInfo actor)
    {
        var name = string.IsNullOrWhiteSpace(actor.FullName) ? actor.Email : actor.FullName;
        return new ContactAudit(actor.Id, name, DateTimeOffset.UtcNow);
    }

    private static ContactDetails MapDetails(Contact contact)
    {
        return new ContactDetails(
            contact.Id,
            contact.Names,
            contact.Surnames,
            contact.Document.Type,
            contact.Document.Number,
            contact.Phones.Select(phone => phone.Value).ToList(),
            contact.Emails.Select(email => email.Value).ToList(),
            contact.PhotoUrl,
            contact.Type,
            contact.CreatedBy.UserId,
            contact.CreatedBy.UserName,
            contact.CreatedBy.At,
            contact.UpdatedBy?.UserId,
            contact.UpdatedBy?.UserName,
            contact.UpdatedBy?.At);
    }
}
