using System.Text.RegularExpressions;

namespace HNCApp.Domain.Contacts;

public sealed record PhoneNumber
{
    private PhoneNumber(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static PhoneNumber Create(string? value)
    {
        var normalized = value?.Trim() ?? string.Empty;

        if (!Regex.IsMatch(normalized, @"^\+[1-9]\d{6,14}$"))
        {
            throw new ContactValidationException(
                "El teléfono debe tener formato internacional E.164, por ejemplo +51987654321.");
        }

        if (normalized.StartsWith("+51", StringComparison.Ordinal) && normalized.Length != 12)
        {
            throw new ContactValidationException(
                "Un teléfono de Perú debe tener el código +51 y 9 dígitos.");
        }

        return new PhoneNumber(normalized);
    }

    public override string ToString() => Value;
}
