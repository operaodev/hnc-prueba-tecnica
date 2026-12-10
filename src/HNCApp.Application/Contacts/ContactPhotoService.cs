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

    public static bool TryValidatePhoto(
        string? fileName,
        string? contentType,
        long length,
        out string? error)
    {
        error = null;

        if (length <= 0)
        {
            error = "La foto está vacía.";
            return false;
        }

        if (length > MaxFileSizeBytes)
        {
            error = "La foto no puede superar los 5 MB.";
            return false;
        }

        var extension = Path.GetExtension(fileName);

        if (string.IsNullOrEmpty(extension)
            || !AllowedTypes.TryGetValue(extension, out var expectedContentType))
        {
            error = "Usá una foto en formato JPG, PNG o WebP.";
            return false;
        }

        if (!string.Equals(expectedContentType, contentType, StringComparison.OrdinalIgnoreCase))
        {
            error = "El archivo no parece ser una foto válida.";
            return false;
        }

        return true;
    }

    private static void Validate(UploadContactPhotoRequest request)
    {
        if (request.Content is null || !request.Content.CanRead)
        {
            throw new ValidationException("El archivo de la foto es obligatorio.");
        }

        if (!TryValidatePhoto(request.FileName, request.ContentType, request.Length, out var error))
        {
            throw new ValidationException(error!);
        }
    }
}
