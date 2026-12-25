using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace MyConsolePad.Windows.Services;

public sealed class ViGEmInstallerService
{
    private const string LatestReleaseApiUrl = "https://api.github.com/repos/nefarius/ViGEmBus/releases/latest";

    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MyConsolePad/1.0");
        return client;
    }

    public async Task<bool> DownloadAndInstallAsync(
        IProgress<string>? statusProgress = null,
        CancellationToken cancellationToken = default)
    {
        statusProgress?.Report("Mencari versi terbaru ViGEmBus...");
        string downloadUrl = await GetLatestInstallerUrlAsync(cancellationToken);

        string tempDir = Path.Combine(Path.GetTempPath(), "MyConsolePad");
        Directory.CreateDirectory(tempDir);
        string installerPath = Path.Combine(tempDir, "ViGEmBusSetup.exe");

        statusProgress?.Report("Mengunduh ViGEmBus installer...");
        await DownloadFileAsync(downloadUrl, installerPath, statusProgress, cancellationToken);

        statusProgress?.Report("Menjalankan installer ViGEmBus (ikuti petunjuk di layar)...");
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = installerPath,
            UseShellExecute = true,
            Verb = "runas"
        });

        if (process is null)
        {
            return false;
        }

        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode == 0;
    }

    private static async Task<string> GetLatestInstallerUrlAsync(CancellationToken ct)
    {
        using var response = await Http.GetAsync(LatestReleaseApiUrl, ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        if (doc.RootElement.TryGetProperty("assets", out var assets))
        {
            foreach (var asset in assets.EnumerateArray())
            {
                string? name = asset.GetProperty("name").GetString();
                string? url = asset.GetProperty("browser_download_url").GetString();
                if (!string.IsNullOrEmpty(name) &&
                    !string.IsNullOrEmpty(url) &&
                    name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    return url;
                }
            }
        }

        throw new InvalidOperationException("Installer ViGEmBus (.exe) tidak ditemukan pada rilis terbaru.");
    }

    private static async Task DownloadFileAsync(
        string url,
        string destinationPath,
        IProgress<string>? statusProgress,
        CancellationToken ct)
    {
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        long? totalBytes = response.Content.Headers.ContentLength;
        await using var input = await response.Content.ReadAsStreamAsync(ct);
        await using var output = File.Create(destinationPath);

        byte[] buffer = new byte[81920];
        long totalRead = 0;
        int bytesRead;

        while ((bytesRead = await input.ReadAsync(buffer, ct)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
            totalRead += bytesRead;

            if (totalBytes is > 0)
            {
                int percent = (int)(totalRead * 100 / totalBytes.Value);
                statusProgress?.Report($"Mengunduh ViGEmBus... {percent}%");
            }
        }
    }
}
