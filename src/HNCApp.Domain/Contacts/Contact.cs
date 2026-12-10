namespace HNCApp.Domain.Contacts;

public sealed class Contact
{
    private Contact(
        Guid id,
        string names,
        string surnames,
        ContactDocument document,
        IReadOnlyList<PhoneNumber> phones,
        IReadOnlyList<EmailAddress> emails,
        string? photoUrl,
        ContactType type,
        ContactAudit createdBy,
        ContactAudit? updatedBy)
    {
        Id = id;
        Names = names;
        Surnames = surnames;
        Document = document;
        Phones = phones;
        Emails = emails;
        PhotoUrl = photoUrl;
        Type = type;
        CreatedBy = createdBy;
        UpdatedBy = updatedBy;
    }

    public Guid Id { get; }

    public string Names { get; private set; }

    public string Surnames { get; private set; }

    public ContactDocument Document { get; private set; }

    public IReadOnlyList<PhoneNumber> Phones { get; private set; }

    public IReadOnlyList<EmailAddress> Emails { get; private set; }

    public string? PhotoUrl { get; private set; }

    public ContactType Type { get; private set; }

    public ContactAudit CreatedBy { get; }

    public ContactAudit? UpdatedBy { get; private set; }

    public static Contact Create(
        Guid id,
        string? names,
        string? surnames,
        ContactDocument? document,
        IEnumerable<string>? phones,
        IEnumerable<string>? emails,
        string? photoUrl,
        ContactType type,
        ContactAudit? createdBy = null,
        ContactAudit? updatedBy = null)
    {
        return Build(
            id,
            names,
            surnames,
            document,
            phones,
            emails,
            photoUrl,
            type,
            createdBy,
            updatedBy,
            enforceContactChannel: true);
    }

    // Reconstruye un contacto ya persistido. No aplica la regla de "teléfono o
    // correo" para no romper datos creados antes de esa regla.
    public static Contact Rehydrate(
        Guid id,
        string? names,
        string? surnames,
        ContactDocument? document,
        IEnumerable<string>? phones,
        IEnumerable<string>? emails,
        string? photoUrl,
        ContactType type,
        ContactAudit? createdBy = null,
        ContactAudit? updatedBy = null)
    {
        return Build(
            id,
            names,
            surnames,
            document,
            phones,
            emails,
            photoUrl,
            type,
            createdBy,
            updatedBy,
            enforceContactChannel: false);
    }

    private static Contact Build(
        Guid id,
        string? names,
        string? surnames,
        ContactDocument? document,
        IEnumerable<string>? phones,
        IEnumerable<string>? emails,
        string? photoUrl,
        ContactType type,
        ContactAudit? createdBy,
        ContactAudit? updatedBy,
        bool enforceContactChannel)
    {
        if (id == Guid.Empty)
        {
            throw new ContactValidationException("El identificador del contacto es obligatorio.");
        }

        EnsureType(type);

        var normalizedPhones = NormalizePhones(phones);
        var normalizedEmails = NormalizeEmails(emails);

        if (enforceContactChannel)
        {
            EnsureAtLeastOneChannel(normalizedPhones, normalizedEmails);
        }

        return new Contact(
            id,
            NormalizeName(names, "nombres"),
            NormalizeName(surnames, "apellidos"),
            document ?? throw new ContactValidationException("El documento es obligatorio."),
            normalizedPhones,
            normalizedEmails,
            NormalizePhotoUrl(photoUrl),
            type,
            NormalizeAudit(createdBy ?? ContactAudit.System()),
            updatedBy is null ? null : NormalizeAudit(updatedBy));
    }

    public void Update(
        string? names,
        string? surnames,
        ContactDocument? document,
        IEnumerable<string>? phones,
        IEnumerable<string>? emails,
        string? photoUrl,
        ContactAudit? updatedBy = null)
    {
        var normalizedNames = NormalizeName(names, "nombres");
        var normalizedSurnames = NormalizeName(surnames, "apellidos");
        var normalizedDocument = document
            ?? throw new ContactValidationException("El documento es obligatorio.");
        var normalizedPhones = NormalizePhones(phones);
        var normalizedEmails = NormalizeEmails(emails);
        EnsureAtLeastOneChannel(normalizedPhones, normalizedEmails);
        var normalizedPhotoUrl = NormalizePhotoUrl(photoUrl);
        var normalizedAudit = NormalizeAudit(updatedBy ?? ContactAudit.System());

        Names = normalizedNames;
        Surnames = normalizedSurnames;
        Document = normalizedDocument;
        Phones = normalizedPhones;
        Emails = normalizedEmails;
        PhotoUrl = normalizedPhotoUrl;
        UpdatedBy = normalizedAudit;
    }

    public void ChangeType(ContactType type)
    {
        EnsureType(type);
        Type = type;
    }

    private static string NormalizeName(string? value, string fieldName)
    {
        var normalized = value?.Trim() ?? string.Empty;

        if (normalized.Length is 0 or > 100)
        {
            throw new ContactValidationException(
                $"Los {fieldName} son obligatorios y no pueden superar los 100 caracteres.");
        }

        return normalized;
    }

    private static IReadOnlyList<PhoneNumber> NormalizePhones(IEnumerable<string>? phones)
    {
        var normalized = (phones ?? [])
            .Where(phone => !string.IsNullOrWhiteSpace(phone))
            .Select(PhoneNumber.Create)
            .ToList();

        if (normalized.Select(phone => phone.Value).Distinct(StringComparer.Ordinal).Count() != normalized.Count)
        {
            throw new ContactValidationException("No se permiten teléfonos duplicados.");
        }

        return normalized;
    }

    private static IReadOnlyList<EmailAddress> NormalizeEmails(IEnumerable<string>? emails)
    {
        var normalized = (emails ?? [])
            .Where(email => !string.IsNullOrWhiteSpace(email))
            .Select(EmailAddress.Create)
            .ToList();

        if (normalized.Select(email => email.Value).Distinct(StringComparer.Ordinal).Count() != normalized.Count)
        {
            throw new ContactValidationException("No se permiten correos duplicados.");
        }

        return normalized;
    }

    private static string? NormalizePhotoUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();

        if (normalized.Length > 500
            || !Uri.TryCreate(normalized, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ContactValidationException("La foto debe ser una URL http o https válida.");
        }

        return normalized;
    }

    private static void EnsureAtLeastOneChannel(
        IReadOnlyList<PhoneNumber> phones,
        IReadOnlyList<EmailAddress> emails)
    {
        if (phones.Count == 0 && emails.Count == 0)
        {
            throw new ContactValidationException(
                "El contacto debe tener al menos un teléfono o un correo.");
        }
    }

    private static ContactAudit NormalizeAudit(ContactAudit audit)
    {
        var userName = string.IsNullOrWhiteSpace(audit.UserName) ? null : audit.UserName.Trim();

        if (userName is { Length: > 150 })
        {
            throw new ContactValidationException(
                "El nombre del usuario de auditoría no puede superar los 150 caracteres.");
        }

        return audit with { UserName = userName };
    }

    private static void EnsureType(ContactType type)
    {
        if (type is not (ContactType.Client or ContactType.Supplier))
        {
            throw new ContactValidationException("El tipo de contacto no es válido.");
        }
    }
}
