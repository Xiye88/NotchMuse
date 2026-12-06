using System.Net;
using System.Text.Json.Nodes;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public abstract class HttpLyricsSource(HttpClient client) : ILyricsSource
{
    public abstract string Name { get; }
    public abstract Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken);
    internal virtual Task<LyricsCandidate?> FetchBestEffortAsync(Track track, CancellationToken ct) => FetchAsync(track, ct);

    protected internal async Task<JsonNode> JsonAsync(string url, CancellationToken ct, HttpContent? content = null, string? referer = null,
        string? userAgent = null, Action<HttpStatusCode, int>? observe = null)
    {
        using var request = new HttpRequestMessage(content is null ? HttpMethod.Get : HttpMethod.Post, url) { Content = content };
        request.Headers.TryAddWithoutValidation("User-Agent", userAgent ??
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36");
        if (referer is not null) request.Headers.Referrer = new Uri(referer);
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
        return JsonNode.Parse(text) ?? throw new InvalidDataException("Empty response");
    }
    protected static string Url(string baseUrl, params (string Key, string Value)[] query) => baseUrl + "?" + string.Join('&', query.Select(p => WebUtility.UrlEncode(p.Key) + "=" + WebUtility.UrlEncode(p.Value)));
    protected static string S(JsonNode? n) => n?.ToString() ?? "";
    protected static double D(JsonNode? n) => double.TryParse(S(n), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0;
    protected static IEnumerable<JsonNode> Rows(JsonNode? n) => n is JsonArray a ? a.OfType<JsonNode>() : [];
    protected static string Artists(JsonNode? n) => string.Join(", ", Rows(n).Select(a => S(a["name"])));

    protected static LyricsCandidate? Rank(Track track, IEnumerable<LyricsCandidate> candidates) =>
        Ranked(track, candidates).FirstOrDefault();

    protected static IReadOnlyList<LyricsCandidate> Ranked(Track track, IEnumerable<LyricsCandidate> candidates)
    {
        var all = candidates.Where(c => c.MatcherScore >= 82 &&
            TrackMatcher.IdentityRejection(track, c.Title, c.Artist, c.Album, c.Duration) is null).ToArray();
        var bound = all.Where(c => TrackMatcher.AlbumMatches(c.Album, track) &&
            (track.Duration <= 0 || Math.Abs(c.Duration - track.Duration) <= 2)).ToArray();
        var pool = TrackMatcher.CollapseRecordingDuplicates(track, bound.Length > 0 ? bound : all);

        if (track.EstimatedTimeline && (!double.IsFinite(track.Duration) || track.Duration <= 0))
            return pool
                .OrderByDescending(c => TrackMatcher.Normalize(c.Title) == TrackMatcher.Normalize(track.Title))
                .ThenByDescending(c => c.MatcherScore)
                .ThenByDescending(c => c.Duration >= 90)
                .ToArray();

        if (TrackMatcher.AllowsArtistlessLookup(track))
        {
            var artists = pool
                .Where(c => Math.Abs(c.Duration - track.Duration) <= 2)
                .Select(c => string.Join(',', TrackMatcher.ArtistGroup(c.Artist).Order()))
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (artists.Length >= 2) return [];
            return pool.OrderBy(c => Math.Abs(c.Duration - track.Duration)).ToArray();
        }

        return pool.Count >= 2 && pool[0].MatcherScore - pool[1].MatcherScore < 6 ? [] : pool;
    }

    protected LyricsCandidate Candidate(Track track, string platform, string id, string title, string artist, string? album, double duration, LyricDocument doc) =>
        new(Name, platform, id, title, artist, album, duration, doc, TrackMatcher.Score(track, title, artist, duration));

    protected static IReadOnlyList<LyricsCandidate> BestEffortRanked(Track track,
        IEnumerable<LyricsCandidate> candidates, int minScore = 55) =>
        candidates.Select(candidate => (Candidate: candidate, Score: BestEffortLyricsMatcher.Score(track, candidate)))
            .Where(item => item.Score > 0 && item.Score >= minScore)
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.Candidate.MatcherScore)
            .Select(item => item.Candidate)
            .ToArray();

    protected static LyricDocument WithTranslations(LyricDocument document, string rawTranslation)
    {
        if (string.IsNullOrWhiteSpace(rawTranslation)) return document;
        var translations = LyricParser.Parse(rawTranslation).Normalized;
        var original = document.Normalized;
        return document with
        {
            Lines = document.Lines.Select(line =>
            {
                var matches = translations.Where(t => Math.Abs(t.Start - (line.Start - document.Offset)) <= .45).ToArray();
                return matches.Length == 1 && original.Count(o => Math.Abs(o.Start - matches[0].Start) <= .45) == 1
                    ? line with { Translation = matches[0].Text } : line;
            }).ToArray()
        };
    }
}
