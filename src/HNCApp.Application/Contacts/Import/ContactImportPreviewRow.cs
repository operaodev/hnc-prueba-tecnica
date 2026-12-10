namespace HNCApp.Application.Contacts.Import;

public sealed record ContactImportPreviewRow(
    ContactImportRawRow Raw,
    ContactImportRow Validated);
