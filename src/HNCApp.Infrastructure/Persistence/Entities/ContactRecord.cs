using HNCApp.Domain.Contacts;

namespace HNCApp.Infrastructure.Persistence.Entities;

public sealed class ContactRecord
{
    public Guid Id { get; set; }

    public string Names { get; set; } = string.Empty;

    public string Surnames { get; set; } = string.Empty;

    public DocumentType DocumentType { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public string? PhotoUrl { get; set; }

    public ContactType Type { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public string? CreatedByName { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public string? UpdatedByName { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public List<ContactPhoneRecord> Phones { get; set; } = [];

    public List<ContactEmailRecord> Emails { get; set; } = [];
}
