using System.Security.Cryptography;
using System.Text.Json;
using System.Text;
using System.Text.RegularExpressions;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed class LyricsCorrectionSync(HttpClient client, string appVersion)
{
    private static readonly string Bucket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    internal static readonly Uri Api = new("https://notchmuse.com/api/v1/");
    private static readonly HashSet<string> Providers = ["NetEase", "QQ", "Kugou", "LRCLIB", "LRCMux", "Soda", "AMLL"];
    private static readonly Regex PrivateText = new(
        @"[/\\@<>\p{C}\p{Zl}\p{Zp}]|%2f|%5c|%40|token|password|secret|authorization|cookie|bearer|account|offset|email|api[_-]?key|javascript:|data:|file:|sk-|ghp_|eyJ[\w-]+\.|\[\d+:\d+|\.(?:lrc|mp3|flac|wav|m4a)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static HttpClient CreateClient() =>
        new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });

    internal static bool Supported(string? provider, string? id) =>
        provider is not null && Providers.Contains(provider) && id is not null &&
        (provider == "NetEase" ? NetEaseLocalQueueIndex.IsSongId(id) :
            Regex.IsMatch(id, provider == "AMLL" ? @"\A(?:[A-Za-z0-9_-]{1,128}|[A-Za-z0-9_-]{1,123}\.ttml)\z" :
                @"\A[A-Za-z0-9_-]{1,128}\z")) && Safe(id);

    private static bool Safe(string value, int limit = 160) =>
        value.Length <= limit && !PrivateText.IsMatch(value.Normalize(NormalizationForm.FormKC));

    private static Track SubmissionTrack(Track track, LyricsCandidate candidate) =>
        track.Duration <= 0 ? track with { Duration = candidate.Duration } : track;

    public static bool CanShare(Track track, LyricsCandidate candidate)
    {
        track = SubmissionTrack(track, candidate);
        if (!Supported(candidate.Provider, candidate.Id) || track.Duration is < 0.01 or > 86400 ||
            !double.IsFinite(track.Duration) || string.IsNullOrWhiteSpace(track.Title) ||
            string.IsNullOrWhiteSpace(track.Artist) || !Safe(track.Title) || !Safe(track.Artist)) return false;
        var key = ManualLyricsStore.RecordingKey(track);
        var parts = key.Split('|');
        return Safe(key, 640) && parts[0] != "unknown" && Regex.IsMatch(parts[0], @"\A[a-z][a-z0-9 ._()-]{0,63}\z") &&
            (parts[1] != "native" || parts[2].Length <= 128) &&
            (parts[1] != "metadata" || Safe(track.Album));
    }

    public async Task ShareAsync(bool consent, Track track, LyricsCandidate candidate, string searchTitle,
        string searchArtist, IReadOnlyList<SourceResult> autoSources, CancellationToken ct = default)
    {
        if (!consent || !CanShare(track, candidate)) return;
        track = SubmissionTrack(track, candidate);
        var key = ManualLyricsStore.RecordingKey(track);
        var parts = key.Split('|');
        var sources = autoSources.Select(source => source.Provider)
            .Where(Providers.Contains)
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).Take(6).ToArray();
        var reason = sources.Length > 0 ? "wrong_match" : "source_missing";
        if (candidate.Duration > 0 && Math.Abs(candidate.Duration - track.Duration) > 5) reason = "duration_mismatch";
        else if (!TrackMatcher.ParseTitle(candidate.Title).Versions.SetEquals(TrackMatcher.ParseTitle(track.Title).Versions))
            reason = "version_mismatch";
        else if (candidate.Title != track.Title || candidate.Artist != track.Artist)
            reason = TrackMatcher.Simplified(candidate.Title + "|" + candidate.Artist) ==
                TrackMatcher.Simplified(track.Title + "|" + track.Artist) ? "traditional_simplified" : "alias";
        var payload = new Dictionary<string, object>
        {
            ["recording_key"] = key, ["platform"] = parts[0], ["title"] = track.Title,
            ["artist"] = track.Artist, ["duration_seconds"] = track.Duration,
            ["chosen_provider"] = candidate.Provider, ["chosen_provider_id"] = candidate.Id!,
            ["document_hash"] = ManualLyricsStore.DocumentHash(candidate.Document),
            ["rules_version"] = "1", ["client_ts"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            ["app_version"] = Regex.IsMatch(appVersion, @"\A[A-Za-z0-9._-]{1,32}\z") ? appVersion : "dev",
            ["auto_sources"] = sources, ["auto_failure_reason"] = reason
        };
        if (parts[1] == "native") payload["native_track_id"] = parts[2];
        if (parts[1] == "isrc") payload["isrc"] = parts[2];
        foreach (var (field, value) in new[] { ("album", track.Album), ("search_title", searchTitle), ("search_artist", searchArtist) })
            if (value.Length > 0 && Safe(value)) payload[field] = value;

        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        if (bytes.Length > 8192) return;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(4));
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Api, "lyrics-corrections"))
        {
            Content = new ByteArrayContent(bytes)
        };
        request.Content.Headers.ContentType = new("application/json");
        request.Headers.Add("X-Device-Hash", Bucket);
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                .ConfigureAwait(false);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException) { }
    }
}
