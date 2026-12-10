using HNCApp.Domain.Contacts;

namespace HNCApp.Application.Contacts.Models;

public sealed record ContactDetails(
    Guid Id,
    string Names,
    string Surnames,
    DocumentType DocumentType,
    string DocumentNumber,
    IReadOnlyList<string> Phones,
    IReadOnlyList<string> Emails,
    string? PhotoUrl,
    ContactType Type,
    Guid? CreatedByUserId,
    string? CreatedByName,
    DateTimeOffset CreatedAt,
    Guid? UpdatedByUserId,
    string? UpdatedByName,
    DateTimeOffset? UpdatedAt);
