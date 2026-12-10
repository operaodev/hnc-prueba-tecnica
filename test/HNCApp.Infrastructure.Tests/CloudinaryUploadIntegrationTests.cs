using System.Net;
using HNCApp.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit.Abstractions;

namespace HNCApp.Infrastructure.Tests;

[Trait("Category", "Cloudinary")]
public sealed class CloudinaryUploadIntegrationTests(ITestOutputHelper output)
{
    // PNG 1x1 válido, suficiente para verificar la subida real.
    private const string PngBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

    [Fact]
    public async Task Uploads_real_image_and_returns_reachable_secure_url()
    {
        var options = ReadOptions();

        if (options is null)
        {
            // Sin credenciales en el entorno (por ejemplo, CI) el test no aplica.
            output.WriteLine("Cloudinary no configurado: test omitido.");
            return;
        }

        var storage = new CloudinaryContactPhotoStorage(Options.Create(options));
        using var content = new MemoryStream(Convert.FromBase64String(PngBase64));

        var url = await storage.UploadAsync(content, "hncapp-integration-test.png", "image/png");
        output.WriteLine($"Foto subida: {url}");

        Assert.StartsWith("https://res.cloudinary.com/", url);

        using var httpClient = new HttpClient();
        using var response = await httpClient.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
    }

    private static CloudinaryOptions? ReadOptions()
    {
        var cloudName = Environment.GetEnvironmentVariable("Cloudinary__CloudName");
        var apiKey = Environment.GetEnvironmentVariable("Cloudinary__ApiKey");
        var apiSecret = Environment.GetEnvironmentVariable("Cloudinary__ApiSecret");

        if (string.IsNullOrWhiteSpace(cloudName)
            || string.IsNullOrWhiteSpace(apiKey)
            || string.IsNullOrWhiteSpace(apiSecret))
        {
            return null;
        }

        return new CloudinaryOptions
        {
            CloudName = cloudName,
            ApiKey = apiKey,
            ApiSecret = apiSecret,
            Folder = Environment.GetEnvironmentVariable("Cloudinary__Folder") ?? "hncapp/contacts"
        };
    }
}
