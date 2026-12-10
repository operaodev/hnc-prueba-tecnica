using HNCApp.Application.Abstractions;
using HNCApp.Domain.Contacts;
using HNCApp.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace HNCApp.Infrastructure.Persistence.Repositories;

public sealed class ContactRepository(AppDbContext dbContext) : IContactRepository
{
    public async Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var record = await WithChildren()
            .SingleOrDefaultAsync(contact => contact.Id == id, cancellationToken);

        return record is null ? null : Map(record);
    }

    public async Task<IReadOnlyList<Contact>> ListAsync(CancellationToken cancellationToken = default)
    {
        var records = await WithChildren()
            .OrderBy(contact => contact.Surnames)
            .ThenBy(contact => contact.Names)
            .ToListAsync(cancellationToken);

        return records.Select(Map).ToList();
    }

    public async Task<bool> ExistsByDocumentAsync(
        ContactDocument document,
        Guid? excludeContactId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Contacts
            .AsNoTracking()
            .Where(contact => contact.DocumentType == document.Type
                              && contact.DocumentNumber == document.Number);

        if (excludeContactId is { } excludedId)
        {
            query = query.Where(contact => contact.Id != excludedId);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        dbContext.Contacts.Add(ToRecord(contact));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Contacts
            .Include(existing => existing.Phones)
            .Include(existing => existing.Emails)
            .SingleOrDefaultAsync(existing => existing.Id == contact.Id, cancellationToken)
            ?? throw new InvalidOperationException("El contacto no existe.");

        record.Names = contact.Names;
        record.Surnames = contact.Surnames;
        record.DocumentType = contact.Document.Type;
        record.DocumentNumber = contact.Document.Number;
        record.PhotoUrl = contact.PhotoUrl;
        record.Type = contact.Type;
        record.UpdatedByUserId = contact.UpdatedBy?.UserId;
        record.UpdatedByName = contact.UpdatedBy?.UserName;
        record.UpdatedAt = contact.UpdatedBy?.At;

        record.Phones.Clear();
        record.Phones.AddRange(contact.Phones.Select(phone => new ContactPhoneRecord
        {
            ContactId = contact.Id,
            Value = phone.Value
        }));

        record.Emails.Clear();
        record.Emails.AddRange(contact.Emails.Select(email => new ContactEmailRecord
        {
            ContactId = contact.Id,
            Value = email.Value
        }));

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Contacts
            .SingleOrDefaultAsync(existing => existing.Id == contact.Id, cancellationToken);

        if (record is null)
        {
            return;
        }

        dbContext.Contacts.Remove(record);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<ContactRecord> WithChildren()
    {
        return dbContext.Contacts
            .AsNoTracking()
            .Include(contact => contact.Phones)
            .Include(contact => contact.Emails);
    }

    private static ContactRecord ToRecord(Contact contact)
    {
        return new ContactRecord
        {
            Id = contact.Id,
            Names = contact.Names,
            Surnames = contact.Surnames,
            DocumentType = contact.Document.Type,
            DocumentNumber = contact.Document.Number,
            PhotoUrl = contact.PhotoUrl,
            Type = contact.Type,
            CreatedByUserId = contact.CreatedBy.UserId,
            CreatedByName = contact.CreatedBy.UserName,
            CreatedAt = contact.CreatedBy.At,
            UpdatedByUserId = contact.UpdatedBy?.UserId,
            UpdatedByName = contact.UpdatedBy?.UserName,
            UpdatedAt = contact.UpdatedBy?.At,
            Phones = contact.Phones
                .Select(phone => new ContactPhoneRecord
                {
                    ContactId = contact.Id,
                    Value = phone.Value
                })
                .ToList(),
            Emails = contact.Emails
                .Select(email => new ContactEmailRecord
                {
                    ContactId = contact.Id,
                    Value = email.Value
                })
                .ToList()
        };
    }

    private static Contact Map(ContactRecord record)
    {
        var createdBy = new ContactAudit(record.CreatedByUserId, record.CreatedByName, record.CreatedAt);
        var updatedBy = record.UpdatedAt is { } updatedAt
            ? new ContactAudit(record.UpdatedByUserId, record.UpdatedByName, updatedAt)
            : null;

        return Contact.Rehydrate(
            record.Id,
            record.Names,
            record.Surnames,
            ContactDocument.Create(record.DocumentType, record.DocumentNumber),
            record.Phones.Select(phone => phone.Value),
            record.Emails.Select(email => email.Value),
            record.PhotoUrl,
            record.Type,
            createdBy,
            updatedBy);
    }
}
