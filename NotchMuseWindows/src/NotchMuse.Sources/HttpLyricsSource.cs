using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public abstract class HttpLyricsSource(HttpClient client) : ILyricsSource
{
    public abstract string Name { get; }
    public abstract Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken);
    internal virtual Task<IReadOnlyList<LyricsCandidate>> SearchManualAsync(Track track, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LyricsCandidate>>([]);

    internal virtual Task<LyricsCandidate?> LoadManualAsync(LyricsCandidate candidate, CancellationToken ct) =>
        Task.FromResult<LyricsCandidate?>(candidate.Document.Lines.Count > 0 ? candidate : null);

    protected static LyricsCandidate[] ManualRows(IEnumerable<LyricsCandidate> rows) =>
        rows.Where(row => !string.IsNullOrWhiteSpace(row.Id) && !string.IsNullOrWhiteSpace(row.Title))
            .DistinctBy(row => row.Id).OrderByDescending(row => row.MatcherScore).Take(6).ToArray();

    protected async Task<JsonNode> JsonAsync(string url, CancellationToken ct, HttpContent? content = null, string? referer = null,
        string? userAgent = null, Action<HttpStatusCode, int>? observe = null, string? cookie = null)
    {
        using var request = new HttpRequestMessage(content is null ? HttpMethod.Get : HttpMethod.Post, url) { Content = content };
        request.Headers.UserAgent.ParseAdd(userAgent ?? "NotchMuse/0.9.0 (Windows)");
        if (referer is not null) request.Headers.Referrer = new Uri(referer);
        if (!string.IsNullOrWhiteSpace(cookie)) request.Headers.TryAddWithoutValidation("Cookie", cookie);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) observe?.Invoke(response.StatusCode, 0);
        response.EnsureSuccessStatusCode();
        // Bound both declared and streamed sizes, including chunked replies.
        if (response.Content.Headers.ContentLength > 4 * 1024 * 1024) throw new InvalidDataException("Response too large");
        await using var input = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var bytes = new MemoryStream(); var buffer = new byte[8192]; int count;
        while ((count = await input.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            if (bytes.Length + count > 4 * 1024 * 1024) throw new InvalidDataException("Response too large");
            bytes.Write(buffer, 0, count);
        }
        observe?.Invoke(response.StatusCode, (int)bytes.Length);
        if (observe is not null && response.StatusCode == HttpStatusCode.OK && bytes.Length == 0)
            return new JsonObject();
        var text = System.Text.Encoding.UTF8.GetString(bytes.ToArray()).Trim();
        if (!text.StartsWith('{') && !text.StartsWith('['))
        {
            var open = text.IndexOf('('); var close = text.LastIndexOf(')');
            if (open < 0 || close <= open) throw new InvalidDataException("Invalid response envelope");
            text = text[(open + 1)..close];
        }
        return ParseTolerantJson(text) ?? throw new InvalidDataException("Empty response");
    }

    internal static JsonNode? ParseTolerantJson(string text)
    {
        using var document = JsonDocument.Parse(text);
        // Scalar nodes can retain elements after the document is disposed.
        return BuildNode(document.RootElement.Clone());

        static JsonNode? BuildNode(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    var obj = new JsonObject();
                    foreach (var property in element.EnumerateObject())
                        obj[property.Name] = BuildNode(property.Value);
                    return obj;

                case JsonValueKind.Array:
                    var array = new JsonArray();
                    foreach (var item in element.EnumerateArray())
                        array.Add(BuildNode(item));
                    return array;

                case JsonValueKind.Null:
                    return null;

                default:
                    return JsonValue.Create(element);
            }
        }
    }

    protected static string Url(string baseUrl, params (string Key, string Value)[] query) =>
        baseUrl + "?" + string.Join('&', query.Select(p =>
            Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value)));
    protected static string S(JsonNode? n) => n?.ToString() ?? "";
    protected static double D(JsonNode? n) => double.TryParse(S(n), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0;
    protected static IEnumerable<JsonNode> Rows(JsonNode? n) => n is JsonArray a ? a.OfType<JsonNode>() : [];
    protected static string Artists(JsonNode? n) => string.Join(", ", Rows(n).Select(a => S(a["name"])));

    protected static LyricsCandidate? Rank(Track track, IEnumerable<LyricsCandidate> candidates) =>
        Ranked(track, candidates).FirstOrDefault();

    protected static IReadOnlyList<LyricsCandidate> Ranked(Track track, IEnumerable<LyricsCandidate> candidates)
    {
        var preferred = PreferAlbum(track, candidates.Where(c => IsAccepted(track, c)));
        var pool = TrackMatcher.CollapseRecordingDuplicates(track, preferred);
        if (pool.Count == 0) return [];
        if (!track.HasKnownDuration)
        {
            var top = pool[0].MatcherScore;
            var contenders = pool.Where(c => top - c.MatcherScore < 6).ToArray();
            return HasDurationAmbiguity(contenders) ? [] : contenders;
        }
        return pool.Count >= 2 && pool[0].MatcherScore - pool[1].MatcherScore < 6 ? [] : pool;
    }

    protected static bool IsAccepted(Track track, LyricsCandidate c) =>
        c.MatcherScore >= 82 && double.IsFinite(c.Duration) && c.Duration > 0 &&
        TrackMatcher.IdentityRejection(track, c.Title, c.Artist, c.Album, c.Duration) is null;

    protected static LyricsCandidate[] PreferAlbum(Track track, IEnumerable<LyricsCandidate> candidates)
    {
        var all = candidates.ToArray();
        var bound = all.Where(c => TrackMatcher.AlbumMatches(c.Album, track) &&
            (!track.HasKnownDuration || Math.Abs(c.Duration - track.Duration) <= 2)).ToArray();
        return bound.Length > 0 ? bound : all;
    }

    protected static bool HasDurationAmbiguity(IReadOnlyCollection<LyricsCandidate> candidates) =>
        candidates.Count > 1 && candidates.Max(c => c.Duration) - candidates.Min(c => c.Duration) > 3;

    protected LyricsCandidate Candidate(Track track, string platform, string id, string title, string artist, string? album, double duration, LyricDocument doc) =>
        new(Name, platform, id, title, artist, album, duration, doc, TrackMatcher.Score(track, title, artist, duration));
}
