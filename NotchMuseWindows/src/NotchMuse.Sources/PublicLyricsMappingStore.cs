using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed class PublicLyricsMappingStore
{
    private const int MaximumBytes = 4 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public sealed record Mapping(string RecordingKey, string Platform, string Provider, string ProviderId,
        string RulesVersion, double ExpectedDuration, double? DurationTolerance, string[] VersionTags,
        string? NativeTrackId, string? Isrc, long VerifiedAt);

    private sealed record Catalog(int SchemaVersion, long CatalogVersion, long GeneratedAt, long ExpiresAt,
        Mapping[] Mappings, HashSet<string> RevokedKeys);

    private readonly HttpClient client;
    private readonly TimeProvider time;
    private readonly string file;
    private readonly SemaphoreSlim refreshGate = new(1);
    private readonly object gate = new();
    private Catalog? catalog;
    private DateTimeOffset nextRefresh;
    private bool refreshFailed;

    public PublicLyricsMappingStore(HttpClient client, string? directory = null, bool isTestBuild = false,
        TimeProvider? timeProvider = null)
    {
        this.client = client;
        time = timeProvider ?? TimeProvider.System;
        file = Path.Combine(directory ?? ManualLyricsStore.DefaultDirectory,
            isTestBuild ? "lyrics_mappings_test.json" : "lyrics_mappings.json");
        try
        {
            using var input = File.OpenRead(file);
            if (input.Length > MaximumBytes) return;
            var bytes = new byte[(int)input.Length];
            input.ReadExactly(bytes);
            catalog = Decode(bytes, time.GetUtcNow());
            if (catalog is { } saved && saved.ExpiresAt > time.GetUtcNow().ToUnixTimeSeconds())
                nextRefresh = DateTimeOffset.FromUnixTimeSeconds(saved.GeneratedAt).AddMinutes(5);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException) { }
    }

    public async Task RefreshAsync(CancellationToken ct, bool force = false)
    {
        await refreshGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var now = time.GetUtcNow();
            lock (gate)
                if (!force && now < nextRefresh) return;

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(1));
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(LyricsCorrectionSync.Api, "lyrics-mappings"));
            request.Headers.CacheControl = new() { NoCache = true };
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength > MaximumBytes) throw new InvalidDataException();
            await using var input = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            using var output = new MemoryStream();
            var buffer = new byte[8192];
            int count;
            while ((count = await input.ReadAsync(buffer, timeout.Token).ConfigureAwait(false)) > 0)
            {
                if (output.Length + count > MaximumBytes) throw new InvalidDataException();
                output.Write(buffer, 0, count);
            }
            var data = output.ToArray();
            var incoming = Decode(data, time.GetUtcNow());
            ct.ThrowIfCancellationRequested();
            lock (gate)
            {
                if (incoming is null || incoming.CatalogVersion < (catalog?.CatalogVersion ?? 0) ||
                    incoming.GeneratedAt < (catalog?.GeneratedAt ?? 0)) throw new InvalidDataException();
                catalog = incoming;
                refreshFailed = false;
                nextRefresh = now.AddMinutes(5);
            }
            try { ManualLyricsStore.WriteAtomically(file, data); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        catch (Exception e) when (LyricsEngine.IsProviderFailure(e, ct))
        {
            lock (gate)
            {
                refreshFailed = true;
                nextRefresh = time.GetUtcNow().AddSeconds(30);
            }
        }
        finally { refreshGate.Release(); }
    }

    public Mapping? Lookup(Track track)
    {
        var key = ManualLyricsStore.RecordingKey(track);
        lock (gate)
        {
            var now = time.GetUtcNow().ToUnixTimeSeconds();
            if (refreshFailed || catalog is not { } available || available.ExpiresAt <= now ||
                available.RevokedKeys.Contains(key)) return null;
            var entry = available.Mappings.FirstOrDefault(mapping => mapping.RecordingKey == key);
            if (entry is null || entry.Platform != track.Platform || entry.RulesVersion != "1" ||
                entry.VerifiedAt <= 0 || entry.VerifiedAt > available.GeneratedAt ||
                !LyricsCorrectionSync.Supported(entry.Provider, entry.ProviderId) ||
                !track.HasKnownDuration || entry.ExpectedDuration is <= 0 or > 86400 ||
                (entry.DurationTolerance ?? 5) is < 0 or > 5 ||
                Math.Abs(track.Duration - entry.ExpectedDuration) > (entry.DurationTolerance ?? 5) ||
                (entry.NativeTrackId is not null && key != $"{track.Platform}|native|{entry.NativeTrackId}") ||
                (entry.Isrc is { } isrc && (ManualLyricsStore.NormalizeIsrc(isrc) != isrc ||
                    (ManualLyricsStore.NormalizeIsrc(track.Isrc) is { } current && current != isrc))) ||
                LyricsSelection.IsExplicitInstrumental(track.Title, track.Album)) return null;
            return VersionTags(track.Title, track.Album).SetEquals(entry.VersionTags) ? entry : null;
        }
    }

    internal static HashSet<string> VersionTags(string title, string? album)
    {
        var text = TrackMatcher.Simplified(title + " " + album).ToLowerInvariant();
        var tags = Regex.Matches(text, @"\b(live|remix|acoustic|instrumental|remaster(?:ed)?|cover|rerecorded)\b")
            .Select(match => match.Value == "remastered" ? "remaster" : match.Value).ToHashSet(StringComparer.Ordinal);
        foreach (var (hint, tag) in new[] { ("现场", "live"), ("混音", "remix"), ("翻唱", "cover"), ("伴奏", "instrumental"), ("重录", "rerecorded") })
            if (text.Contains(hint, StringComparison.Ordinal)) tags.Add(tag);
        if (tags.Contains("remaster"))
            foreach (Match year in Regex.Matches(text, @"\b(?:19|20)\d{2}\b")) tags.Add("remaster:" + year.Value);
        return tags;
    }

    private static Catalog? Decode(byte[] bytes, DateTimeOffset now)
    {
        using var document = JsonDocument.Parse(bytes);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("sha256", out var digest) ||
            digest.ValueKind != JsonValueKind.String) return null;
        var canonical = new StringBuilder();
        WriteCanonical(root, canonical, omitDigest: true);
        var actual = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToString())));
        if (!actual.Equals(digest.GetString(), StringComparison.OrdinalIgnoreCase)) return null;
        var value = root.Deserialize<Catalog>(JsonOptions);
        if (value is not { SchemaVersion: 1, CatalogVersion: >= 0, GeneratedAt: > 0, Mappings: not null, RevokedKeys: not null } ||
            value.GeneratedAt > now.ToUnixTimeSeconds() + 300 || value.ExpiresAt <= value.GeneratedAt ||
            value.ExpiresAt - value.GeneratedAt > 86400 ||
            value.Mappings.Any(mapping => mapping is null || mapping.RecordingKey is null || mapping.VersionTags is null) ||
            value.Mappings.Select(mapping => mapping.RecordingKey).Distinct(StringComparer.Ordinal).Count() != value.Mappings.Length)
            return null;
        return value;
    }

    // The server signs compact UTF-8 JSON with sorted property names and unescaped Unicode.
    private static void WriteCanonical(JsonElement element, StringBuilder output, bool omitDigest = false)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            output.Append('{');
            var first = true;
            foreach (var property in element.EnumerateObject().Where(p => !omitDigest || p.Name != "sha256")
                .OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                if (!first) output.Append(',');
                first = false;
                AppendQuoted(property.Name, output);
                output.Append(':');
                WriteCanonical(property.Value, output);
            }
            output.Append('}');
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            output.Append('[');
            var first = true;
            foreach (var item in element.EnumerateArray())
            {
                if (!first) output.Append(',');
                first = false;
                WriteCanonical(item, output);
            }
            output.Append(']');
        }
        else if (element.ValueKind == JsonValueKind.String) AppendQuoted(element.GetString()!, output);
        else output.Append(element.GetRawText());
    }

    private static void AppendQuoted(string text, StringBuilder output)
    {
        output.Append('"');
        foreach (var c in text)
        {
            output.Append(c switch
            {
                '"' => "\\\"", '\\' => "\\\\", '\b' => "\\b", '\f' => "\\f",
                '\n' => "\\n", '\r' => "\\r", '\t' => "\\t",
                < ' ' => FormattableString.Invariant($"\\u{(int)c:x4}"),
                _ => c.ToString()
            });
        }
        output.Append('"');
    }
}
