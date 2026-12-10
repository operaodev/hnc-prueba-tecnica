using System.Diagnostics;
using Microsoft.Playwright;

namespace HNCApp.Web.Tests;

public sealed class WebAppFixture : IAsyncLifetime
{
    public const string BaseUrl = "http://localhost:5121";

    private Process? _appProcess;

    public IPlaywright Playwright { get; private set; } = null!;

    public IBrowser Browser { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _appProcess = await EnsureAppIsRunningAsync();

        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();

        var channel = Environment.GetEnvironmentVariable("PLAYWRIGHT_CHANNEL");
        var launchOptions = new BrowserTypeLaunchOptions
        {
            Headless = true
        };

        if (string.IsNullOrWhiteSpace(channel))
        {
            launchOptions.Channel = "msedge";
        }
        else if (channel != "chromium")
        {
            launchOptions.Channel = channel;
        }

        Browser = await Playwright.Chromium.LaunchAsync(launchOptions);
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.CloseAsync();
        }

        Playwright?.Dispose();

        if (_appProcess is { HasExited: false })
        {
            _appProcess.Kill(entireProcessTree: true);
        }
    }

    private static async Task<Process?> EnsureAppIsRunningAsync()
    {
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };

        if (await IsUpAsync(httpClient))
        {
            return null;
        }

        var repoRoot = FindRepositoryRoot();
        var process = Process.Start(new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = "run --project src/HNCApp.Web --launch-profile http --no-build",
            WorkingDirectory = repoRoot,
            UseShellExecute = false
        }) ?? throw new InvalidOperationException("No se pudo iniciar la aplicación para los E2E.");

        var deadline = DateTime.UtcNow.AddSeconds(120);

        while (DateTime.UtcNow < deadline)
        {
            if (process.HasExited)
            {
                throw new InvalidOperationException(
                    $"La aplicación terminó con código {process.ExitCode} antes de quedar disponible.");
            }

            if (await IsUpAsync(httpClient))
            {
                return process;
            }

            await Task.Delay(1000);
        }

        process.Kill(entireProcessTree: true);
        throw new TimeoutException("La aplicación no quedó disponible para los E2E en 120 segundos.");
    }

    private static async Task<bool> IsUpAsync(HttpClient httpClient)
    {
        try
        {
            using var response = await httpClient.GetAsync($"{BaseUrl}/login");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "HNCApp.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("No se encontró la raíz del repositorio.");
    }
}

[CollectionDefinition("web-e2e")]
public sealed class WebE2ECollection : ICollectionFixture<WebAppFixture>;
