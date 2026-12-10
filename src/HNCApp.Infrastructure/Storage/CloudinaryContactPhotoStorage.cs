using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using HNCApp.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace HNCApp.Infrastructure.Storage;

public sealed class CloudinaryContactPhotoStorage : IContactPhotoStorage
{
    private const string DefaultFolder = "hncapp/contacts";

    private readonly CloudinaryOptions _options;
    private readonly Func<ImageUploadParams, CancellationToken, Task<ImageUploadResult>> _upload;

    public CloudinaryContactPhotoStorage(IOptions<CloudinaryOptions> options)
    {
        _options = options.Value;
        _upload = UploadToCloudinaryAsync;
    }

    internal CloudinaryContactPhotoStorage(
        IOptions<CloudinaryOptions> options,
        Func<ImageUploadParams, CancellationToken, Task<ImageUploadResult>> upload)
    {
        _options = options.Value;
        _upload = upload;
    }

    public async Task<string> UploadAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        EnsureConfigured();

        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, content),
            Folder = string.IsNullOrWhiteSpace(_options.Folder) ? DefaultFolder : _options.Folder,
            PublicId = Guid.NewGuid().ToString("N"),
            Transformation = new Transformation()
                .Width(800)
                .Height(800)
                .Crop("limit")
                .Quality("auto")
        };

        var result = await _upload(uploadParams, cancellationToken);

        if (result.Error is not null)
        {
            throw new InvalidOperationException($"No se pudo subir la foto: {result.Error.Message}");
        }

        return result.SecureUrl?.ToString()
            ?? throw new InvalidOperationException("Cloudinary no devolvió una URL segura para la foto.");
    }

    private async Task<ImageUploadResult> UploadToCloudinaryAsync(
        ImageUploadParams parameters,
        CancellationToken cancellationToken)
    {
        var account = new Account(_options.CloudName, _options.ApiKey, _options.ApiSecret);
        var cloudinary = new Cloudinary(account);
        cloudinary.Api.Secure = true;

        return await cloudinary.UploadAsync(parameters, cancellationToken);
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_options.CloudName)
            || string.IsNullOrWhiteSpace(_options.ApiKey)
            || string.IsNullOrWhiteSpace(_options.ApiSecret))
        {
            throw new InvalidOperationException(
                "Faltan las credenciales de Cloudinary: configurá Cloudinary:CloudName, Cloudinary:ApiKey y Cloudinary:ApiSecret.");
        }
    }
}
