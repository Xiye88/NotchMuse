using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace NotchMuse.App.Services;

internal static class KuGouArtwork
{
    private const int MaxBytes = 2 * 1024 * 1024;
    private const int MaxCacheEntries = 16;
    private static readonly Dictionary<string, byte[]> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static async Task<byte[]?> FetchAsync(HttpClient client, string hash, CancellationToken ct)
    {
        if (hash.Length != 32 || !hash.All(char.IsAsciiHexDigit) || ct.IsCancellationRequested) return null;
        lock (Cache)
        {
            if (Cache.TryGetValue(hash, out var cached)) return cached;
        }

        using var request = CancellationTokenSource.CreateLinkedTokenSource(ct);
        request.CancelAfter(client.Timeout);
        var token = request.Token;
        try
        {
            var infoUrl = $"http://m.kugou.com/app/i/getSongInfo.php?cmd=playInfo&hash={hash}";
            using var info = await client.GetAsync(infoUrl, token).ConfigureAwait(false);
            if (!info.IsSuccessStatusCode) return null;

            using var json = JsonDocument.Parse(await info.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            var url = ReadUrl(json.RootElement, "album_img");
            if (string.IsNullOrWhiteSpace(url)) url = ReadUrl(json.RootElement, "imgUrl");
            if (string.IsNullOrWhiteSpace(url) ||
                !Uri.TryCreate(url.Trim().Replace("{size}", "400", StringComparison.Ordinal), UriKind.Absolute, out var uri) ||
                uri.Scheme is not ("http" or "https")) return null;

            using var image = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if (!image.IsSuccessStatusCode || image.Content.Headers.ContentLength is > MaxBytes) return null;

            using var stream = await image.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using var body = new MemoryStream();
            var buffer = new byte[8192];
            int read;
            while ((read = await stream.ReadAsync(buffer.AsMemory(), token).ConfigureAwait(false)) > 0)
            {
                if (body.Length + read > MaxBytes) return null;
                body.Write(buffer, 0, read);
            }
            if (body.Length == 0 || token.IsCancellationRequested) return null;

            var bytes = body.ToArray();
            lock (Cache)
            {
                if (Cache.TryGetValue(hash, out var cached)) return cached;
                if (Cache.Count == MaxCacheEntries) Cache.Remove(Cache.Keys.First());
                Cache.Add(hash, bytes);
            }
            return bytes;
        }
        catch (Exception e) when (e is HttpRequestException or IOException or JsonException or
                                  OperationCanceledException or ObjectDisposedException)
        {
            return null;
        }
    }

    private static string? ReadUrl(JsonElement root, string property) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(property, out var value) &&
        value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
