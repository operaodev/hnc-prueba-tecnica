using CloudinaryDotNet.Actions;
using HNCApp.Infrastructure.Storage;
using Microsoft.Extensions.Options;

namespace HNCApp.Infrastructure.Tests;

public sealed class CloudinaryContactPhotoStorageTests
{
    private static readonly Uri SecureUrl =
        new("https://res.cloudinary.com/demo/image/upload/hncapp/contacts/foto.jpg");

    [Fact]
    public async Task UploadAsync_throws_when_credentials_are_missing()
    {
        var storage = new CloudinaryContactPhotoStorage(
            Options.Create(new CloudinaryOptions()),
            (_, _) => throw new InvalidOperationException("No debería subir sin credenciales."));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => storage.UploadAsync(NewStream(), "foto.jpg", "image/jpeg"));
    }

    [Fact]
    public async Task UploadAsync_sends_expected_parameters_and_returns_secure_url()
    {
        ImageUploadParams? sent = null;
        var storage = new CloudinaryContactPhotoStorage(
            Options.Create(NewOptions()),
            (parameters, _) =>
            {
                sent = parameters;
                return Task.FromResult(new ImageUploadResult { SecureUrl = SecureUrl });
            });
        using var content = NewStream();

        var url = await storage.UploadAsync(content, "foto.jpg", "image/jpeg");

        Assert.Equal(SecureUrl.ToString(), url);
        Assert.NotNull(sent);
        Assert.Equal("hncapp/contacts", sent!.Folder);
        Assert.False(string.IsNullOrWhiteSpace(sent.PublicId));
        Assert.NotNull(sent.Transformation);
        Assert.Equal("foto.jpg", sent.File.FileName);
        Assert.Same(content, sent.File.Stream);
    }

    [Fact]
    public async Task UploadAsync_uses_default_folder_when_not_configured()
    {
        ImageUploadParams? sent = null;
        var options = NewOptions();
        options.Folder = " ";
        var storage = new CloudinaryContactPhotoStorage(
            Options.Create(options),
            (parameters, _) =>
            {
                sent = parameters;
                return Task.FromResult(new ImageUploadResult { SecureUrl = SecureUrl });
            });

        await storage.UploadAsync(NewStream(), "foto.png", "image/png");

        Assert.Equal("hncapp/contacts", sent!.Folder);
    }

    [Fact]
    public async Task UploadAsync_throws_when_cloudinary_returns_error()
    {
        var storage = new CloudinaryContactPhotoStorage(
            Options.Create(NewOptions()),
            (_, _) => Task.FromResult(new ImageUploadResult
            {
                Error = new Error { Message = "Invalid credentials" }
            }));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => storage.UploadAsync(NewStream(), "foto.jpg", "image/jpeg"));

        Assert.Contains("Invalid credentials", exception.Message);
    }

    [Fact]
    public async Task UploadAsync_throws_when_secure_url_is_missing()
    {
        var storage = new CloudinaryContactPhotoStorage(
            Options.Create(NewOptions()),
            (_, _) => Task.FromResult(new ImageUploadResult()));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => storage.UploadAsync(NewStream(), "foto.jpg", "image/jpeg"));
    }

    private static CloudinaryOptions NewOptions() => new()
    {
        CloudName = "demo",
        ApiKey = "key",
        ApiSecret = "secret"
    };

    private static MemoryStream NewStream() => new(new byte[16]);
}
