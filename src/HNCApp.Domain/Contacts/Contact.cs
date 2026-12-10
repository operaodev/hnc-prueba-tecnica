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
        ContactType type)
    {
        Id = id;
        Names = names;
        Surnames = surnames;
        Document = document;
        Phones = phones;
        Emails = emails;
        PhotoUrl = photoUrl;
        Type = type;
    }

    public Guid Id { get; }

    public string Names { get; private set; }

    public string Surnames { get; private set; }

    public ContactDocument Document { get; private set; }

    public IReadOnlyList<PhoneNumber> Phones { get; private set; }

    public IReadOnlyList<EmailAddress> Emails { get; private set; }

    public string? PhotoUrl { get; private set; }

    public ContactType Type { get; private set; }

    public static Contact Create(
        Guid id,
        string? names,
        string? surnames,
        ContactDocument? document,
        IEnumerable<string>? phones,
        IEnumerable<string>? emails,
        string? photoUrl,
        ContactType type)
    {
        if (id == Guid.Empty)
        {
            throw new ContactValidationException("El identificador del contacto es obligatorio.");
        }

        EnsureType(type);

        return new Contact(
            id,
            NormalizeName(names, "nombres"),
            NormalizeName(surnames, "apellidos"),
            document ?? throw new ContactValidationException("El documento es obligatorio."),
            NormalizePhones(phones),
            NormalizeEmails(emails),
            NormalizePhotoUrl(photoUrl),
            type);
    }

    public void Update(
        string? names,
        string? surnames,
        ContactDocument? document,
        IEnumerable<string>? phones,
        IEnumerable<string>? emails,
        string? photoUrl)
    {
        Names = NormalizeName(names, "nombres");
        Surnames = NormalizeName(surnames, "apellidos");
        Document = document ?? throw new ContactValidationException("El documento es obligatorio.");
        Phones = NormalizePhones(phones);
        Emails = NormalizeEmails(emails);
        PhotoUrl = NormalizePhotoUrl(photoUrl);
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
            .Select(PhoneNumber.Create)
            .ToList();

        if (normalized.Count == 0)
        {
            throw new ContactValidationException("El contacto debe tener al menos un teléfono.");
        }

        if (normalized.Select(phone => phone.Value).Distinct(StringComparer.Ordinal).Count() != normalized.Count)
        {
            throw new ContactValidationException("No se permiten teléfonos duplicados.");
        }

        return normalized;
    }

    private static IReadOnlyList<EmailAddress> NormalizeEmails(IEnumerable<string>? emails)
    {
        var normalized = (emails ?? [])
            .Select(EmailAddress.Create)
            .ToList();

        if (normalized.Count == 0)
        {
            throw new ContactValidationException("El contacto debe tener al menos un correo.");
        }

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

    private static void EnsureType(ContactType type)
    {
        if (type is not (ContactType.Client or ContactType.Supplier))
        {
            throw new ContactValidationException("El tipo de contacto no es válido.");
        }
    }
}
