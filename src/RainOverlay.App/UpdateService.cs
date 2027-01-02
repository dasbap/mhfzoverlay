using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace RainOverlay.App;

internal sealed record UpdateCheckResult(bool Available, string? Version, string? DownloadUrl, string Message, string? Sha256);

internal static class UpdateService
{
    private const string ReleaseApi = "https://api.github.com/repos/dasbap/mhfzoverlay/releases/latest";
    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("RainOverlay-Updater/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        using var response = await Client.GetAsync(ReleaseApi, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return new(false, null, null, "Aucune release n'est encore publiée. La vérification est prête pour les prochaines versions.", null);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        string tag = root.TryGetProperty("tag_name", out var tagElement) ? tagElement.GetString() ?? "" : "";
        string normalized = tag.TrimStart('v', 'V');
        if (!Version.TryParse(normalized, out var remoteVersion) || !Version.TryParse(BuildInfo.Version, out var localVersion))
            return new(false, null, null, "La version publiée ou la version locale n'a pas un format reconnu.", null);
        if (remoteVersion <= localVersion)
            return new(false, tag, null, $"RainOverlay est à jour ({BuildInfo.Version}).", null);
        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return new(false, tag, null, $"La version {tag} existe, mais son installateur n'est pas encore disponible.", null);
        foreach (var asset in assets.EnumerateArray())
        {
            string name = asset.TryGetProperty("name", out var nameElement) ? nameElement.GetString() ?? "" : "";
            string url = asset.TryGetProperty("browser_download_url", out var urlElement) ? urlElement.GetString() ?? "" : "";
            string digest = asset.TryGetProperty("digest", out var digestElement) ? digestElement.GetString() ?? "" : "";
            if (!name.Equals($"RainOverlay-Setup-{normalized}.exe", StringComparison.OrdinalIgnoreCase)) continue;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || uri.Host != "github.com")
                return new(false, tag, null, "L'adresse de téléchargement de la release est invalide.", null);
            string? sha256 = ParseSha256Digest(digest);
            if (sha256 is null)
            {
                string checksumName = $"RainOverlay-Setup-{normalized}.exe.sha256";
                var checksumAsset = assets.EnumerateArray().FirstOrDefault(a => a.TryGetProperty("name", out var n) && string.Equals(n.GetString(), checksumName, StringComparison.OrdinalIgnoreCase));
                if (checksumAsset.ValueKind == JsonValueKind.Object && checksumAsset.TryGetProperty("browser_download_url", out var checksumUrlElement))
                {
                    string checksumUrl = checksumUrlElement.GetString() ?? "";
                    if (Uri.TryCreate(checksumUrl, UriKind.Absolute, out var checksumUri) && checksumUri.Scheme == Uri.UriSchemeHttps && checksumUri.Host == "github.com")
                        sha256 = ParseSha256Text(await Client.GetStringAsync(checksumUri, cancellationToken));
                }
            }
            if (sha256 is null && root.TryGetProperty("body", out var bodyElement))
                sha256 = ParseSha256Text(bodyElement.GetString() ?? "");
            if (sha256 is null) return new(false, tag, null, $"La version {tag} est disponible, mais son empreinte SHA-256 est absente ou invalide.", null);
            return new(true, tag, url, $"Une mise à jour est disponible : {tag} (version actuelle : {BuildInfo.Version}).", sha256);
        }
        return new(false, tag, null, $"La version {tag} existe, mais l'installateur RainOverlay-Setup-{normalized}.exe est absent.", null);
    }

    internal static string? ParseSha256Digest(string digest)
    {
        string value = digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..] : digest;
        value = value.Trim();
        return value.Length == 64 && value.All(Uri.IsHexDigit) ? value.ToLowerInvariant() : null;
    }

    internal static string? ParseSha256Text(string text)
    {
        foreach (string token in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            string? value = ParseSha256Digest(token);
            if (value is not null) return value;
        }
        return null;
    }

    internal static string BuildInstallerArguments(string installDirectory)
    {
        string directory = Path.GetFullPath(installDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return $"/SILENT /SUPPRESSMSGBOXES /NORESTART /DIR=\"{directory}\"";
    }

    public static async Task<string> DownloadAndStartInstallerAsync(UpdateCheckResult update, CancellationToken cancellationToken = default)
    {
        if (!update.Available || update.DownloadUrl is null) throw new InvalidOperationException("Aucune mise à jour téléchargeable.");
        using var response = await Client.GetAsync(update.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength is long length && (length <= 0 || length > 300L * 1024 * 1024))
            throw new InvalidDataException("Taille de l'installateur invalide.");
        string path = Path.Combine(Path.GetTempPath(), $"RainOverlay-Update-{Guid.NewGuid():N}.exe");
        try
        {
            await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var destination = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await source.CopyToAsync(destination, cancellationToken);
            if (update.Sha256 is not null)
            {
                await using var file = File.OpenRead(path);
                string actual = Convert.ToHexString(await SHA256.HashDataAsync(file, cancellationToken));
                if (!actual.Equals(update.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("La vérification SHA-256 de l'installateur a échoué.");
            }
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, Arguments = BuildInstallerArguments(AppContext.BaseDirectory) });
            return path;
        }
        catch
        {
            try { File.Delete(path); } catch (IOException) { }
            throw;
        }
    }
}