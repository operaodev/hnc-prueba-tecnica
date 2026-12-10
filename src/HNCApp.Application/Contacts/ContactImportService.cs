using System.Globalization;
using System.Text;
using HNCApp.Application.Abstractions;
using HNCApp.Application.Common.Exceptions;
using HNCApp.Application.Contacts.Import;
using HNCApp.Application.Contacts.Models;
using HNCApp.Domain.Contacts;

namespace HNCApp.Application.Contacts;

public sealed class ContactImportService(
    IContactImportReader reader,
    IContactRepository contactRepository,
    ContactService contactService,
    ContactPhotoService photoService)
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;

    private static readonly char[] ValueSeparators = [';', '|', ','];

    public async Task<IReadOnlyList<ContactImportRow>> ImportAsync(
        Stream content,
        ContactImportFormat format,
        CancellationToken cancellationToken = default)
    {
        var preview = await PreviewAsync(content, format, cancellationToken);
        return preview.Select(row => row.Validated).ToList();
    }

    public static bool TryGetFormat(string? fileName, out ContactImportFormat format)
    {
        switch (Path.GetExtension(fileName)?.ToLowerInvariant())
        {
            case ".csv":
                format = ContactImportFormat.Csv;
                return true;
            case ".xlsx":
                format = ContactImportFormat.Excel;
                return true;
            default:
                format = default;
                return false;
        }
    }

    public static void EnsureFileIsAllowed(string? fileName, long length)
    {
        if (length <= 0)
        {
            throw new ValidationException("El archivo está vacío.");
        }

        if (length > MaxFileSizeBytes)
        {
            throw new ValidationException("El archivo es demasiado grande. El máximo es 10 MB.");
        }

        if (!TryGetFormat(fileName, out _))
        {
            throw new ValidationException("Elegí un archivo de Excel (.xlsx) o CSV.");
        }
    }

    public async Task<IReadOnlyList<ContactImportPreviewRow>> PreviewFileAsync(
        Stream content,
        string? fileName,
        long length,
        CancellationToken cancellationToken = default)
    {
        EnsureFileIsAllowed(fileName, length);
        TryGetFormat(fileName, out var format);

        return await PreviewAsync(content, format, cancellationToken);
    }

    public async Task<IReadOnlyList<ContactImportPreviewRow>> PreviewAsync(
        Stream content,
        ContactImportFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var rawRows = await reader.ReadAsync(content, format, cancellationToken);
        var nonEmptyRows = rawRows.Where(row => !IsEmpty(row)).ToList();
        var validatedRows = await ValidateAsync(nonEmptyRows, cancellationToken);

        return nonEmptyRows
            .Zip(validatedRows, (raw, validated) => new ContactImportPreviewRow(raw, validated))
            .ToList();
    }

    public async Task<IReadOnlyList<ContactImportRow>> ValidateAsync(
        IReadOnlyList<ContactImportRawRow> rawRows,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rawRows);

        var seenDocuments = new HashSet<ContactDocument>();
        var rows = new List<ContactImportRow>(rawRows.Count);

        foreach (var raw in rawRows)
        {
            rows.Add(await ValidateRowAsync(raw, seenDocuments, cancellationToken));
        }

        return rows;
    }

    public async Task<bool> ContactExistsAsync(
        DocumentType documentType,
        string? documentNumber,
        Guid? excludeContactId = null,
        CancellationToken cancellationToken = default)
    {
        var document = ContactDocument.Create(documentType, documentNumber);
        return await ContactExistsAsync(document, excludeContactId, cancellationToken);
    }

    public async Task<bool> ContactExistsAsync(
        ContactDocument document,
        Guid? excludeContactId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        return await contactRepository.ExistsByDocumentAsync(
            document,
            excludeContactId,
            cancellationToken);
    }

    public async Task<Guid> AddAsync(
        ContactImportRow row,
        UploadContactPhotoRequest? photo = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.Status != ContactImportStatus.Valid)
        {
            throw new ValidationException("Este contacto todavía tiene datos para revisar.");
        }

        if (row.DocumentType is null || row.Type is null)
        {
            throw new ValidationException("Faltan datos obligatorios para agregar el contacto.");
        }

        var photoUrl = photo is null
            ? null
            : await photoService.UploadPhotoAsync(photo, cancellationToken);

        return await contactService.CreateContactAsync(new CreateContactRequest
        {
            Names = row.Names,
            Surnames = row.Surnames,
            DocumentType = row.DocumentType.Value,
            DocumentNumber = row.DocumentNumber,
            Phones = row.Phones,
            Emails = row.Emails,
            PhotoUrl = photoUrl,
            Type = row.Type.Value
        }, cancellationToken);
    }

    public async Task<ContactImportAddResult> AddAllAsync(
        IReadOnlyList<ContactImportAddItem> items,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        var added = new List<int>();
        var errors = new List<ContactImportAddError>();

        foreach (var item in items)
        {
            try
            {
                await AddAsync(item.Row, item.Photo, cancellationToken);
                added.Add(item.Row.RowNumber);
            }
            catch (Exception exception)
                when (exception is ValidationException
                      or ContactPolicyException
                      or ContactValidationException
                      or InvalidOperationException)
            {
                errors.Add(new ContactImportAddError(item.Row.RowNumber, exception.Message));
            }
        }

        return new ContactImportAddResult(added, errors);
    }

    private async Task<ContactImportRow> ValidateRowAsync(
        ContactImportRawRow raw,
        HashSet<ContactDocument> seenDocuments,
        CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        var names = NormalizeName(raw.Names, "nombre", errors);
        var surnames = NormalizeName(raw.Surnames, "apellido", errors);

        var documentType = ParseDocumentType(raw.DocumentType);
        if (documentType is null)
        {
            errors.Add("Elegí el tipo de documento.");
        }

        var documentNumber = raw.DocumentNumber?.Trim() ?? string.Empty;
        ContactDocument? document = null;

        if (documentType is { } type)
        {
            try
            {
                document = ContactDocument.Create(type, documentNumber);
                documentNumber = document.Number;
            }
            catch (ContactValidationException exception)
            {
                errors.Add(exception.Message);
            }
        }

        if (document is not null)
        {
            if (!seenDocuments.Add(document))
            {
                errors.Add("Este documento está repetido en la planilla.");
            }
            else if (await ContactExistsAsync(document, cancellationToken: cancellationToken))
            {
                errors.Add("Ya existe un contacto con este documento.");
            }
        }

        var phones = ParsePhones(raw.Phones, errors);
        var emails = ParseEmails(raw.Emails, errors);

        if (phones.Count == 0 && emails.Count == 0)
        {
            errors.Add("Agregá al menos un teléfono o un correo.");
        }

        var contactType = ParseContactType(raw.Type);
        if (contactType is null)
        {
            errors.Add("Elegí si el contacto es cliente o proveedor.");
        }

        return new ContactImportRow(
            raw.RowNumber,
            names,
            surnames,
            documentType,
            documentNumber,
            phones,
            emails,
            contactType,
            errors.Count == 0 ? ContactImportStatus.Valid : ContactImportStatus.Incomplete,
            errors);
    }

    private static string NormalizeName(string? value, string label, List<string> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;

        if (normalized.Length == 0)
        {
            errors.Add($"Ingresá el {label}.");
        }
        else if (normalized.Length > 100)
        {
            errors.Add($"El {label} no puede superar los 100 caracteres.");
        }

        return normalized;
    }

    private static DocumentType? ParseDocumentType(string? value)
    {
        return NormalizeToken(value) switch
        {
            "dni" => DocumentType.Dni,
            "ce" or "carnet de extranjeria" or "carnet de extranjeria ce" or "foreignercard" =>
                DocumentType.ForeignerCard,
            _ => null
        };
    }

    private static ContactType? ParseContactType(string? value)
    {
        return NormalizeToken(value) switch
        {
            "cliente" or "client" => ContactType.Client,
            "proveedor" or "supplier" => ContactType.Supplier,
            _ => null
        };
    }

    private static IReadOnlyList<string> ParsePhones(string? value, List<string> errors)
    {
        var phones = new List<PhoneNumber>();

        foreach (var item in SplitValues(value))
        {
            try
            {
                phones.Add(PhoneNumber.Create(item));
            }
            catch (ContactValidationException)
            {
                errors.Add($"El teléfono «{item}» no es válido. Usalo con código de país, por ejemplo +51 987 654 321.");
            }
        }

        var normalized = phones.Select(phone => phone.Value).ToList();
        if (normalized.Distinct(StringComparer.Ordinal).Count() != normalized.Count)
        {
            errors.Add("Hay teléfonos repetidos en este contacto.");
        }

        return normalized.Distinct(StringComparer.Ordinal).ToList();
    }

    private static IReadOnlyList<string> ParseEmails(string? value, List<string> errors)
    {
        var emails = new List<EmailAddress>();

        foreach (var item in SplitValues(value))
        {
            try
            {
                emails.Add(EmailAddress.Create(item));
            }
            catch (ContactValidationException)
            {
                errors.Add($"El correo «{item}» no es válido.");
            }
        }

        var normalized = emails.Select(email => email.Value).ToList();
        if (normalized.Distinct(StringComparer.Ordinal).Count() != normalized.Count)
        {
            errors.Add("Hay correos repetidos en este contacto.");
        }

        return normalized.Distinct(StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<string> SplitValues(string? value)
    {
        return (value ?? string.Empty).Split(
            ValueSeparators,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static string NormalizeToken(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder
            .ToString()
            .Normalize(NormalizationForm.FormC)
            .Replace("  ", " ")
            .Trim();
    }

    private static bool IsEmpty(ContactImportRawRow row)
    {
        return string.IsNullOrWhiteSpace(row.Names)
               && string.IsNullOrWhiteSpace(row.Surnames)
               && string.IsNullOrWhiteSpace(row.DocumentType)
               && string.IsNullOrWhiteSpace(row.DocumentNumber)
               && string.IsNullOrWhiteSpace(row.Phones)
               && string.IsNullOrWhiteSpace(row.Emails)
               && string.IsNullOrWhiteSpace(row.Type);
    }
}
