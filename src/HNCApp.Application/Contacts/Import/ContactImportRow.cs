using HNCApp.Domain.Contacts;

namespace HNCApp.Application.Contacts.Import;

public sealed record ContactImportRow(
    int RowNumber,
    string Names,
    string Surnames,
    DocumentType? DocumentType,
    string DocumentNumber,
    IReadOnlyList<string> Phones,
    IReadOnlyList<string> Emails,
    ContactType? Type,
    ContactImportStatus Status,
    IReadOnlyList<string> Errors);
