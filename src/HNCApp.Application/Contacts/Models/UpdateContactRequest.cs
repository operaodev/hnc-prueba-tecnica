using HNCApp.Domain.Contacts;

namespace HNCApp.Application.Contacts.Models;

public sealed class UpdateContactRequest
{
    public string Names { get; set; } = string.Empty;

    public string Surnames { get; set; } = string.Empty;

    public DocumentType DocumentType { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public IReadOnlyList<string> Phones { get; set; } = [];

    public IReadOnlyList<string> Emails { get; set; } = [];

    public string? PhotoUrl { get; set; }

    public ContactType Type { get; set; }
}
