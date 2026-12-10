using HNCApp.Domain.Contacts;

namespace HNCApp.Application.Contacts.Models;

public sealed record ContactListItem(
    Guid Id,
    string Names,
    string Surnames,
    DocumentType DocumentType,
    string DocumentNumber,
    string? PhotoUrl,
    ContactType Type,
    string? CreatedByName,
    DateTimeOffset CreatedAt,
    string? UpdatedByName,
    DateTimeOffset? UpdatedAt);
