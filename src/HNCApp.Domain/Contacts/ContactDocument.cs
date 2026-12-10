using System.Text.RegularExpressions;

namespace HNCApp.Domain.Contacts;

public sealed record ContactDocument
{
    private ContactDocument(DocumentType type, string number)
    {
        Type = type;
        Number = number;
    }

    public DocumentType Type { get; }

    public string Number { get; }

    public static ContactDocument Create(DocumentType type, string? number)
    {
        var normalized = number?.Trim() ?? string.Empty;

        switch (type)
        {
            case DocumentType.Dni:
                if (!Regex.IsMatch(normalized, @"^\d{8}$"))
                {
                    throw new ContactValidationException("El DNI debe tener exactamente 8 dígitos.");
                }

                break;

            case DocumentType.ForeignerCard:
                normalized = normalized.ToUpperInvariant();
                if (!Regex.IsMatch(normalized, @"^[A-Z0-9]{9,12}$"))
                {
                    throw new ContactValidationException(
                        "El Carnet de Extranjería debe tener entre 9 y 12 caracteres alfanuméricos.");
                }

                break;

            default:
                throw new ContactValidationException("El tipo de documento no es válido.");
        }

        return new ContactDocument(type, normalized);
    }
}
