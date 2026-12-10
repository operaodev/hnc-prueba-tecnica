namespace HNCApp.Application.Contacts.Import;

public sealed record ContactImportRawRow(
    int RowNumber,
    string? Names,
    string? Surnames,
    string? DocumentType,
    string? DocumentNumber,
    string? Phones,
    string? Emails,
    string? Type);
