using System.Net.Mail;

namespace HNCApp.Domain.Contacts;

public sealed record EmailAddress
{
    private EmailAddress(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static EmailAddress Create(string? value)
    {
        var normalized = value?.Trim().ToLowerInvariant() ?? string.Empty;

        if (normalized.Length is 0 or > 254
            || !MailAddress.TryCreate(normalized, out var parsed)
            || !string.Equals(parsed?.Address, normalized, StringComparison.OrdinalIgnoreCase))
        {
            throw new ContactValidationException("El correo electrónico no es válido.");
        }

        return new EmailAddress(normalized);
    }

    public override string ToString() => Value;
}
