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
                "El teléfono debe incluir el código del país. Por ejemplo: +51 987 654 321.");
        }

        if (normalized.StartsWith("+51", StringComparison.Ordinal) && normalized.Length != 12)
        {
            throw new ContactValidationException(
                "Para Perú, ingresá un celular de 9 dígitos.");
        }

        return new PhoneNumber(normalized);
    }

    public override string ToString() => Value;
}
