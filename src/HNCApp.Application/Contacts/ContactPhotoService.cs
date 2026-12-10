using HNCApp.Application.Abstractions;
using HNCApp.Application.Common.Exceptions;
using HNCApp.Application.Contacts.Models;
using HNCApp.Domain.Contacts;

namespace HNCApp.Application.Contacts;

public sealed class ContactPhotoService(
    IContactPhotoStorage photoStorage,
    ICurrentUser currentUser)
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    public async Task<string> UploadPhotoAsync(
        UploadContactPhotoRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetAsync(cancellationToken);

        // Quien puede crear un cliente puede subir la foto de un contacto.
        ContactAccessPolicy.EnsureCanCreate(actor.Roles, ContactType.Client);

        Validate(request);

        return await photoStorage.UploadAsync(
            request.Content,
            request.FileName,
            request.ContentType,
            cancellationToken);
    }

    private static void Validate(UploadContactPhotoRequest request)
    {
        if (request.Content is null || !request.Content.CanRead)
        {
            throw new ValidationException("El archivo de la foto es obligatorio.");
        }

        if (request.Length <= 0)
        {
            throw new ValidationException("El archivo de la foto está vacío.");
        }

        if (request.Length > MaxFileSizeBytes)
        {
            throw new ValidationException("La foto no puede superar los 5 MB.");
        }

        var extension = Path.GetExtension(request.FileName);

        if (string.IsNullOrEmpty(extension)
            || !AllowedTypes.TryGetValue(extension, out var expectedContentType))
        {
            throw new ValidationException("La foto debe ser JPEG, PNG o WebP.");
        }

        if (!string.Equals(expectedContentType, request.ContentType, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("El tipo de archivo no coincide con la extensión de la foto.");
        }
    }
}
