using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed class LrclibSource(HttpClient client) : HttpLyricsSource(client)
{
    public override string Name => "LRCLIB";
    public override async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken)
    {
        const string search = "https://lrclib.net/api/search";
        var candidates = ParseRows(Rows(await JsonAsync(Url(search, ("track_name", track.Title),
            ("artist_name", track.Artist)), cancellationToken)), track);
        if (candidates.Length == 0 && TrackMatcher.SearchQuery(track) is { Length: > 0 } query)
        {
            try
            {
                candidates = ParseRows(Rows(await JsonAsync(Url(search, ("q", query)), cancellationToken)), track);
            }
            catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.NotFound) { }
        }
        if (candidates.Length == 0 && track.HasKnownDuration)
        {
            try
            {
                var direct = await JsonAsync(Url("https://lrclib.net/api/get", ("track_name", track.Title), ("artist_name", track.Artist),
                    ("album_name", track.Album), ("duration", Math.Round(track.Duration).ToString(CultureInfo.InvariantCulture))), cancellationToken);
                candidates = ParseRows([direct], track);
            }
            catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.NotFound) { }
        }

        if (HasUnmarkedScriptConflict(candidates.Select(x => x.Script), track) ||
            candidates.GroupBy(x => MetadataKey(x.Candidate)).Any(g => HasScriptConflict(g.Select(x => x.Script)))) return null;

        var usable = PreferAlbum(track, candidates.Select(x => x.Candidate).Where(c => IsAccepted(track, c)));
        var topScore = usable.Select(c => c.MatcherScore).DefaultIfEmpty().Max();
        var contenders = usable.Where(c => topScore - c.MatcherScore < 6);
        var untimedDuplicates = new HashSet<LyricsCandidate>();
        foreach (var group in contenders.GroupBy(MetadataKey))
        {
            var items = group.ToArray();
            for (var i = 0; i < items.Length; i++)
            for (var j = i + 1; j < items.Length; j++)
            {
                var a = items[i]; var b = items[j];
                var album = TrackMatcher.Normalize(a.Album ?? "");
                var durationDelta = Math.Abs(a.Duration - b.Duration);
                if (album.Length > 0 && album == TrackMatcher.Normalize(b.Album ?? "") &&
                    TrackMatcher.ParseTitle(a.Title).Versions.SetEquals(TrackMatcher.ParseTitle(b.Title).Versions) &&
                    durationDelta <= 1 && (a.Document.Lines.Count == 0) != (b.Document.Lines.Count == 0))
                {
                    untimedDuplicates.Add(a.Document.Lines.Count == 0 ? a : b);
                    continue;
                }

                var identical = durationDelta <= 1 && IdenticalLyrics(a.Document, b.Document);
                var comparable = track.HasKnownDuration && a.Document.Lines.Count >= 5 && b.Document.Lines.Count >= 5 &&
                    Math.Abs(a.Duration - track.Duration) <= 2 && Math.Abs(b.Duration - track.Duration) <= 2 &&
                    LyricsSelection.TimelinesAgree(a, b);
                if (!identical && !comparable) return null;
            }
        }

        var unique = usable.Where(c => !untimedDuplicates.Contains(c))
            .GroupBy(MetadataKey)
            .Select(g => g.OrderByDescending(c => c.MatcherScore)
                .ThenBy(c => track.HasKnownDuration ? Math.Abs(c.Duration - track.Duration) : 0)
                .First());
        var selected = Rank(track, track.HasKnownDuration ? unique : usable.Where(c => !untimedDuplicates.Contains(c)));
        return selected is { Document.Lines.Count: > 0 } &&
            !HasSuspiciousKana(candidates.First(x => ReferenceEquals(x.Candidate, selected)).Script, track) ? selected : null;
    }

    internal override async Task<IReadOnlyList<LyricsCandidate>> SearchManualAsync(Track track, CancellationToken ct)
    {
        var json = await JsonAsync(Url("https://lrclib.net/api/search", ("track_name", track.Title),
            ("artist_name", track.Artist)), ct);
        return ManualRows(ParseRows(Rows(json), track).Select(row => row.Candidate)
            .Where(candidate => candidate.Document.Lines.Count > 0));
    }

    internal override async Task<LyricsCandidate?> LoadManualAsync(LyricsCandidate candidate, CancellationToken ct)
    {
        if (candidate.Document.Lines.Count > 0) return candidate;
        var row = await JsonAsync("https://lrclib.net/api/get/" + Uri.EscapeDataString(candidate.Id!), ct);
        var track = new Track(candidate.Title, candidate.Artist, candidate.Album ?? "", candidate.Duration);
        return ParseRows([row], track).Select(item => item.Candidate).FirstOrDefault(item => item.Id == candidate.Id);
    }

    private (LyricsCandidate Candidate, LyricScript Script)[] ParseRows(IEnumerable<JsonNode> rows, Track track) =>
        rows.Where(r => S(r["instrumental"]) != "true" && !string.IsNullOrWhiteSpace(S(r["syncedLyrics"])) && D(r["duration"]) > 0)
            .Select(r =>
            {
                var lyrics = S(r["syncedLyrics"]);
                return (Candidate(track, "lrclib", S(r["id"]), S(r["trackName"]), S(r["artistName"]),
                    S(r["albumName"]), D(r["duration"]), LyricParser.Parse(lyrics)), ScriptOf(lyrics));
            }).ToArray();

    private static (string Title, string Artists) MetadataKey(LyricsCandidate c) =>
        (TrackMatcher.Normalize(c.Title), string.Join(',', TrackMatcher.ArtistGroup(c.Artist).Order(StringComparer.Ordinal)));

    private static bool IdenticalLyrics(LyricDocument a, LyricDocument b)
    {
        var first = a.Normalized;
        var second = b.Normalized;
        return first.Count == second.Count && first.Zip(second).All(pair =>
            (pair.First with { Words = null }) == (pair.Second with { Words = null }) &&
            (pair.First.Words ?? []).SequenceEqual(pair.Second.Words ?? []));
    }

    private enum LyricScript { Other, Kana, Hangul }

    private static bool HasUnmarkedScriptConflict(IEnumerable<LyricScript> scripts, Track track) =>
        !new[] { track.Title, track.Artist, track.Album }.Any(s => HasMarker(s, "jp|japanese|kr|korean")) &&
        HasScriptConflict(scripts);

    private static bool HasScriptConflict(IEnumerable<LyricScript> scripts)
    {
        var set = scripts.ToHashSet();
        return set.Contains(LyricScript.Kana) && set.Contains(LyricScript.Hangul);
    }

    private static bool HasSuspiciousKana(LyricScript script, Track track) =>
        script == LyricScript.Kana && new[] { track.Title, track.Artist, track.Album }.All(s =>
            !HasMarker(s, "jp|japanese") && s.EnumerateRunes().All(r =>
                !Rune.IsLetter(r) || r.Value is >= 0x41 and <= 0x7a or >= 0xc0 and <= 0x24f
                    or >= 0x1e00 and <= 0x1eff or >= 0xff21 and <= 0xff5a));

    private static bool HasMarker(string value, string markers) =>
        Regex.IsMatch(value, $@"(?<![\p{{L}}\p{{N}}])(?:{markers})(?![\p{{L}}\p{{N}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static LyricScript ScriptOf(string value)
    {
        var kana = value.Count(c => c is >= '\u3040' and <= '\u30ff' or >= '\uff66' and <= '\uff9d');
        var hangul = value.Count(c => c is >= '\u1100' and <= '\u11ff' or >= '\u3130' and <= '\u318f'
            or >= '\uac00' and <= '\ud7af');
        if (kana >= 4 && kana > hangul * 10) return LyricScript.Kana;
        if (hangul >= 4 && hangul > kana * 10) return LyricScript.Hangul;
        return LyricScript.Other;
    }
}

public sealed class NetEaseSource(HttpClient client, NetEaseLocalQueueIndex? localQueue = null) : HttpLyricsSource(client)
{
    private const string DesktopUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36";
    private const string PcSearchCookie = "os=pc; appver=1.5.0.75771;";
    private static readonly string[] SearchEndpoints =
    [
        "https://music.163.com/api/search/get",
        "https://music.163.com/api/cloudsearch/pc",
        "https://music.163.com/api/search/get/web"
    ];
    private int preferredEndpointIndex;

    public override string Name => "NetEase";

    public override async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken)
    {
        var matchingTrack = track with { Artist = track.Artist.Replace('/', ',') };
        var exactTrack = matchingTrack;
        if (track.Platform == "netease" && !NetEaseLocalQueueIndex.IsSongId(track.NativeId) &&
            localQueue is not null && !LyricsSelection.IsExplicitInstrumental(track.Title, track.Album))
            exactTrack = await Task.Run(() => localQueue.EnrichFromWebDb(matchingTrack), cancellationToken).ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();
        LyricsCandidate? exactLyrics = null;
        if (exactTrack.Platform == "netease" && NetEaseLocalQueueIndex.IsSongId(exactTrack.NativeId) &&
            !LyricsSelection.IsExplicitInstrumental(exactTrack.Title, exactTrack.Album))
        {
            // Local metadata binds this ID to the current recording.
            var exact = Candidate(exactTrack, "netease", exactTrack.NativeId!, exactTrack.Title, exactTrack.Artist,
                exactTrack.Album, exactTrack.Duration, new([])) with { LiveIdentityVerified = true };
            try { exactLyrics = await LoadLyrics(exact, cancellationToken); }
            catch (Exception e) when (LyricsEngine.IsProviderFailure(e, cancellationToken)) { }
            if (exactLyrics is not null && CanReturnExact(exactTrack, exactLyrics)) return exactLyrics;
        }

        if (track.Platform == "netease" && localQueue is not null &&
            !LyricsSelection.IsExplicitInstrumental(track.Title, track.Album))
        {
            try
            {
                if (await FetchFromLocalCacheAsync(matchingTrack, cancellationToken) is { } cached)
                    return cached;
            }
            catch (Exception e) when (LyricsEngine.IsProviderFailure(e, cancellationToken)) { }
        }

        var queries = new[] { TrackMatcher.SearchQuery(track), TrackMatcher.Simplified(track.Title) }
            .Where(q => !string.IsNullOrWhiteSpace(q))
            .Distinct(StringComparer.Ordinal);

        var receivedSearchReply = false;
        foreach (var query in queries)
        {
            LyricsCandidate[] candidates;
            try
            {
                candidates = await SearchCatalogAsync(query, 10, exactLyrics is null, matchingTrack, cancellationToken);
                receivedSearchReply = true;
            }
            catch (Exception e) when (receivedSearchReply && LyricsEngine.IsProviderFailure(e, cancellationToken))
            {
                continue;
            }

            // An ID without verified duration can use catalog metadata for that same ID.
            if (exactLyrics is { } lyrics)
            {
                var catalogSong = candidates.FirstOrDefault(candidate => candidate.Id == lyrics.Id);
                if (catalogSong is not null)
                {
                    var exact = catalogSong with { Document = lyrics.Document, Evidence = lyrics.Evidence, LiveIdentityVerified = true };
                    if (CanReturnExact(matchingTrack, exact)) return exact;
                }
                candidates = DeduplicateRecordings(candidates);
            }
            var song = Rank(matchingTrack, candidates);
            if (song is null && matchingTrack.HasKnownDuration && matchingTrack.Duration <= 65)
            {
                var recordings = candidates.Select(c => c with
                {
                    MatcherScore = TrackMatcher.Score(
                        matchingTrack with { Duration = c.Duration }, c.Title, c.Artist, c.Duration)
                }).Where(c => IsAccepted(matchingTrack with { Duration = c.Duration }, c))
                    .Take(2)
                    .ToArray();

                if (recordings.Length == 1)
                    song = recordings[0];
            }

            if (song is not null)
                return await LoadLyrics(song, cancellationToken);
        }

        return null;
    }

    private async Task<LyricsCandidate?> FetchFromLocalCacheAsync(Track matchingTrack, CancellationToken ct)
    {
        var recentIds = localQueue!.RecentCacheSongIds(15);
        if (recentIds.Count == 0) return null;

        var json = await JsonAsync(Url("https://music.163.com/api/song/detail/",
            ("ids", $"[{string.Join(',', recentIds)}]")), ct, referer: "https://music.163.com/");
        var recency = recentIds.Select((id, index) => (id, index)).ToDictionary(item => item.id, item => item.index);
        var expectedTitle = TrackMatcher.ParseTitle(matchingTrack.Title);
        var candidates = new List<(LyricsCandidate Candidate, Track Track, int Recency)>();
        foreach (var row in Rows(json["songs"]))
        {
            var id = S(row["id"]);
            if (!recency.TryGetValue(id, out var recencyIndex)) continue;
            var (title, artist, album, duration) = ReadSongMetadata(row);
            if (!double.IsFinite(duration) || duration <= 0 || LyricsSelection.IsExplicitInstrumental(title, album))
                continue;

            var resolvedTrack = matchingTrack.HasKnownDuration ? matchingTrack : matchingTrack with { Duration = duration };
            var candidate = Candidate(resolvedTrack, "netease", id, title, artist, album, duration, new([]));
            if (!IsAccepted(resolvedTrack, candidate))
            {
                var parsedTitle = TrackMatcher.ParseTitle(title);
                if (!TrackMatcher.ArtistsMatchWithCollabFallback(matchingTrack.Artist, artist) ||
                    expectedTitle.Name != parsedTitle.Name || !expectedTitle.Versions.SetEquals(parsedTitle.Versions) ||
                    TrackMatcher.IdentityRejection(resolvedTrack with { Artist = artist }, title, artist, album, duration) is not null)
                    continue;

                candidate = candidate with { MatcherScore = Math.Max(candidate.MatcherScore, 95) };
            }
            candidates.Add((candidate, resolvedTrack, recencyIndex));
        }

        if (candidates.Count == 0) return null;
        var (best, bestTrack, _) = candidates.OrderByDescending(item => item.Candidate.MatcherScore)
            .ThenBy(item => item.Recency).First();
        var loaded = await LoadLyrics(best, ct);
        return loaded is not null && (loaded.Evidence == LyricsEvidence.Instrumental ||
            loaded.Document.Lines.Count > 0 && (loaded.Evidence == LyricsEvidence.PlainLyrics ||
                LyricsSelection.Rejection(loaded, bestTrack) is null))
            ? loaded with { LiveIdentityVerified = true }
            : null;
    }

    private static bool CanReturnExact(Track track, LyricsCandidate candidate) =>
        IsAccepted(track, candidate) &&
        !LyricsSelection.IsExplicitInstrumental(candidate.Title, candidate.Album ?? "") &&
        (candidate.Evidence == LyricsEvidence.Instrumental || LyricsSelection.Rejection(candidate, track) is null);

    internal override async Task<IReadOnlyList<LyricsCandidate>> SearchManualAsync(Track track, CancellationToken ct)
    {
        var queries = new[] { TrackMatcher.SearchQuery(track), TrackMatcher.Simplified(track.Title) }
            .Where(query => !string.IsNullOrWhiteSpace(query))
            .Distinct(StringComparer.Ordinal);
        foreach (var query in queries)
        {
            try
            {
                var rows = ManualRows(await SearchCatalogAsync(query, 20, false, track, ct));
                if (rows.Length > 0) return rows;
            }
            catch (Exception e) when (LyricsEngine.IsProviderFailure(e, ct)) { }
        }
        return [];
    }

    internal override Task<LyricsCandidate?> LoadManualAsync(LyricsCandidate candidate, CancellationToken ct) =>
        LoadLyrics(candidate, ct);

    private async Task<LyricsCandidate[]> SearchCatalogAsync(string query, int limit, bool deduplicateRecordings,
        Track matchingTrack, CancellationToken ct)
    {
        var form = Url("", ("s", query), ("type", "1"), ("limit", limit.ToString(CultureInfo.InvariantCulture)), ("offset", "0"))[1..];
        HttpRequestException? lastHttpError = null;
        var httpFailures = 0;
        var preferredIndex = Volatile.Read(ref preferredEndpointIndex);
        for (var offset = 0; offset < SearchEndpoints.Length; offset++)
        {
            ct.ThrowIfCancellationRequested();
            var endpointIndex = (preferredIndex + offset) % SearchEndpoints.Length;
            var endpoint = SearchEndpoints[endpointIndex];
            var usePcHeaders = endpointIndex != 0;
            using var content = new StringContent(form, Encoding.UTF8);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/x-www-form-urlencoded");
            try
            {
                var json = await JsonAsync(endpoint, ct, content, "https://music.163.com/",
                    userAgent: usePcHeaders ? DesktopUserAgent : null, cookie: usePcHeaders ? PcSearchCookie : null);
                var candidates = ParseSearchCandidates(json, matchingTrack, deduplicateRecordings);
                if (candidates.Length > 0)
                {
                    Volatile.Write(ref preferredEndpointIndex, endpointIndex);
                    return candidates;
                }
            }
            catch (Exception e) when (!ct.IsCancellationRequested &&
                e is HttpRequestException or JsonException or InvalidDataException or InvalidOperationException)
            {
                if (e is HttpRequestException httpError)
                {
                    lastHttpError = httpError;
                    httpFailures++;
                }
            }
        }
        ct.ThrowIfCancellationRequested();
        if (httpFailures == SearchEndpoints.Length && lastHttpError is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(lastHttpError);
        return [];
    }

    private LyricsCandidate[] ParseSearchCandidates(JsonNode json, Track matchingTrack, bool deduplicateRecordings = true)
    {
        var code = json["code"];
        if (code is not null && D(code) != 200) return [];

        var songs = Rows(json["result"]?["songs"])
            .Select(row =>
            {
                var (title, artist, album, duration) = ReadSongMetadata(row);
                return Candidate(matchingTrack, "netease", S(row["id"]), title, artist, album, duration, new([]));
            })
            .Where(c => !string.IsNullOrWhiteSpace(c.Id));
        return deduplicateRecordings ? DeduplicateRecordings(songs) : songs.ToArray();
    }

    private static (string Title, string Artist, string Album, double Duration) ReadSongMetadata(JsonNode row)
    {
        var artist = Artists(row["artists"]);
        if (string.IsNullOrWhiteSpace(artist)) artist = Artists(row["ar"]);
        var album = S(row["album"]?["name"] ?? row["al"]?["name"]);
        var durationMs = D(row["duration"]);
        if (durationMs <= 0) durationMs = D(row["dt"]);
        return (S(row["name"]), artist, album, durationMs / 1000);
    }

    private static LyricsCandidate[] DeduplicateRecordings(IEnumerable<LyricsCandidate> songs) => songs
        .DistinctBy(c => (TrackMatcher.Normalize(c.Title),
            string.Join(',', TrackMatcher.ArtistGroup(c.Artist).Order(StringComparer.Ordinal)),
            TrackMatcher.Normalize(c.Album ?? ""), Math.Round(c.Duration, MidpointRounding.AwayFromZero)))
        .ToArray();

    private static bool IsPureMusicFlag(JsonNode? node) =>
        (node is JsonValue value && value.TryGetValue<bool>(out var flag) && flag) ||
        string.Equals(S(node), "true", StringComparison.OrdinalIgnoreCase);

    private async Task<LyricsCandidate?> LoadLyrics(LyricsCandidate song, CancellationToken ct)
    {
        const string referer = "https://music.163.com/";
        try
        {
            var rich = await JsonAsync(Url("https://music.163.com/api/song/lyric/v1",
                ("id", song.Id!), ("lv", "-1"), ("kv", "-1"), ("tv", "-1"),
                ("rv", "-1"), ("yv", "-1"), ("ytv", "-1"), ("yrv", "-1")),
                ct, referer: referer);

            if (ParseLyrics(song, rich) is { } candidate)
                return candidate;
        }
        catch (Exception e) when (!ct.IsCancellationRequested &&
            e is HttpRequestException or OperationCanceledException or JsonException or
                InvalidDataException or InvalidOperationException)
        {
            // The public legacy endpoint can still have lyrics for this recording.
        }

        ct.ThrowIfCancellationRequested();
        var legacy = await JsonAsync(Url("https://music.163.com/api/song/lyric",
            ("id", song.Id!), ("lv", "-1"), ("tv", "-1"), ("kv", "-1")),
            ct, referer: referer);
        return ParseLyrics(song, legacy);
    }

    private static LyricsCandidate? ParseLyrics(LyricsCandidate song, JsonNode lyrics)
    {
        var code = lyrics["code"];
        if (code is not null && D(code) != 200)
            return null;

        if (IsPureMusicFlag(lyrics["pureMusic"]))
            return song with { Evidence = LyricsEvidence.Instrumental };

        var doc = LyricParser.ParseRich(S(lyrics["yrc"]?["lyric"]), false);
        var lrcText = S(lyrics["lrc"]?["lyric"]);
        if (doc.Lines.Count == 0)
            doc = LyricParser.Parse(lrcText);
        if (doc.Lines.Count == 0 && !string.IsNullOrWhiteSpace(lrcText))
        {
            var plain = LyricParser.ParsePlain(lrcText);
            if (plain.Lines.Count >= 6)
            {
                return song with
                {
                    Document = plain,
                    Evidence = LyricsEvidence.PlainLyrics
                };
            }
        }
        if (doc.Lines.Count == 0)
            return null;

        var translation = lyrics["tlyric"] as JsonObject;
        var translations = LyricParser.Parse(S(translation?["lyric"])).Normalized;
        var originals = doc.Normalized;
        var lines = doc.Lines.Select(line =>
        {
            var matches = translations.Where(t => Math.Abs(t.Start - (line.Start - doc.Offset)) <= .45).ToArray();
            return matches.Length == 1 && originals.Count(o => Math.Abs(o.Start - matches[0].Start) <= .45) == 1
                ? line with { Translation = matches[0].Text }
                : line;
        }).ToArray();

        return song with { Document = doc with { Lines = lines } };
    }
}

public sealed class QqSource(HttpClient client) : HttpLyricsSource(client)
{
    public override string Name => "QQ";

    public override async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        var completedQuery = false;
        var queries = new[]
        {
            TrackMatcher.SearchQuery(track),
            track.Title + " " + track.Artist,
            TrackMatcher.Simplified(track.Title),
            track.Title
        }.Select(query => query.Trim()).Where(query => query.Length > 0).Distinct(StringComparer.Ordinal);

        foreach (var query in queries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LyricsCandidate? smartbox = null;
            try
            {
                smartbox = await SearchSmartbox(track, query, cancellationToken);
            }
            catch (Exception e) when (!cancellationToken.IsCancellationRequested &&
                e is HttpRequestException or OperationCanceledException or JsonException or
                    InvalidDataException or InvalidOperationException)
            {
                // Continue with the desktop search endpoint for this query.
            }

            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                IReadOnlyList<LyricsCandidate> songs;
                if (smartbox is not null)
                {
                    songs = [smartbox];
                }
                else
                {
                    songs = Ranked(track, await SearchDesktopAsync(track, query, cancellationToken));
                }

                if (await LoadLyrics(songs, cancellationToken) is { } candidate)
                    return candidate;

                completedQuery = true;
            }
            catch (Exception e) when (!cancellationToken.IsCancellationRequested &&
                e is HttpRequestException or OperationCanceledException or JsonException or
                    InvalidDataException or InvalidOperationException)
            {
                lastError = e;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (!completedQuery && lastError is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(lastError).Throw();

        return null;
    }

    private async Task<LyricsCandidate[]> SearchDesktopAsync(Track track, string query, CancellationToken ct)
    {
        var body = new
        {
            comm = new { ct = 19, cv = "1859", uin = "0" },
            req_1 = new
            {
                method = "DoSearchForQQMusicDesktop",
                module = "music.search.SearchCgiService",
                param = new { grp = 1, num_per_page = 20, page_num = 1, query, search_type = 0 }
            }
        };
        using var content = new ByteArrayContent(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body, new JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        })));
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        var json = await JsonAsync("https://u.y.qq.com/cgi-bin/musicu.fcg", ct, content, "https://c.y.qq.com/");
        return Rows(json["req_1"]?["data"]?["body"]?["song"]?["list"]).Select(row => Song(track, row)).ToArray();
    }

    internal override async Task<IReadOnlyList<LyricsCandidate>> SearchManualAsync(Track track, CancellationToken ct) =>
        ManualRows(await SearchDesktopAsync(track, $"{track.Title} {track.Artist}".Trim(), ct));

    internal override Task<LyricsCandidate?> LoadManualAsync(LyricsCandidate candidate, CancellationToken ct) =>
        LoadLyrics([candidate], ct);

    private async Task<LyricsCandidate?> LoadLyrics(IReadOnlyList<LyricsCandidate> songs, CancellationToken ct)
    {
        foreach (var song in songs.Take(8))
        {
            var lyrics = await JsonAsync(Url("https://c.y.qq.com/lyric/fcgi-bin/fcg_query_lyric_new.fcg",
                ("callback", "MusicJsonCallback_lrc"), ("songmid", song.Id!), ("g_tk", "5381"),
                ("jsonpCallback", "MusicJsonCallback_lrc"), ("format", "jsonp"),
                ("loginUin", "0"), ("hostUin", "0"), ("inCharset", "utf8"), ("outCharset", "utf8"),
                ("notice", "0"), ("platform", "yqq"), ("needNewCode", "0")),
                ct, referer: "https://c.y.qq.com/");

            var raw = WebUtility.HtmlDecode(S(lyrics["lyric"]));
            if (!raw.Contains('['))
            {
                try
                {
                    raw = Encoding.UTF8.GetString(Convert.FromBase64String(raw));
                }
                catch (FormatException)
                {
                    continue;
                }
            }

            var doc = LyricParser.Parse(raw);
            if (doc.Lines.Count > 0)
                return song with { Document = doc };
        }

        return null;
    }

    private async Task<LyricsCandidate?> SearchSmartbox(Track track, string query, CancellationToken ct)
    {
        var json = await JsonAsync(Url("https://c.y.qq.com/splcloud/fcgi-bin/smartbox_new.fcg",
            ("key", query), ("format", "json")), ct, referer: "https://y.qq.com/");

        // Smartbox has no duration. Only the single-song detail can establish it.
        var metadataDuration = track.HasKnownDuration ? track.Duration : 2;
        var matches = Rows(json["data"]?["song"]?["itemlist"])
            .Select(row => Candidate(track, "qq", S(row["mid"]), S(row["name"]), S(row["singer"]),
                null, metadataDuration, new([])))
            .Where(c => IsAccepted(track, c) && !string.IsNullOrWhiteSpace(c.Id))
            .DistinctBy(c => c.Id)
            .ToArray();

        if (!track.HasKnownDuration && matches.Length != 1)
            return null;

        var mid = Rank(track, matches)?.Id;
        if (mid is null)
            return null;

        const string callback = "getOneSongInfoCallback";
        var details = await JsonAsync(Url("https://c.y.qq.com/v8/fcg-bin/fcg_play_single_song.fcg",
            ("songmid", mid), ("tpl", "yqq_song_detail"), ("format", "jsonp"),
            ("callback", callback), ("jsonpCallback", callback), ("g_tk", "5381"),
            ("loginUin", "0"), ("hostUin", "0"), ("outCharset", "utf8"),
            ("notice", "0"), ("platform", "yqq"), ("needNewCode", "0")),
            ct, referer: "https://c.y.qq.com/");

        var song = Rank(track, Rows(details["data"]).Select(row => Song(track, row)));
        return song?.Id == mid ? song : null;
    }

    private LyricsCandidate Song(Track track, JsonNode row) =>
        Candidate(track, "qq", S(row["mid"]), S(row["title"]), Artists(row["singer"]),
            S(row["album"]?["name"]), D(row["interval"]), new([]));
}

public sealed class SodaSource(HttpClient client, SodaLocalQueueIndex? queueIndex = null,
    SodaSource.EmptyResponseCircuit? pcCircuit = null) : HttpLyricsSource(client)
{
    private const string Base = "https://api.qishui.com";
    private static readonly string Device = $"738{Random.Shared.Next(10000000, 100000000)}{Random.Shared.Next(10000000, 100000000)}";
    private static readonly string Install = $"739{Random.Shared.Next(10000000, 100000000)}{Random.Shared.Next(10000000, 100000000)}";
    private static readonly EmptyResponseCircuit DefaultCircuit = new();
    private readonly EmptyResponseCircuit circuit = pcCircuit ?? DefaultCircuit;
    private static readonly SodaLocalQueueIndex DefaultQueue = new();
    private readonly SodaLocalQueueIndex localQueue = queueIndex ?? DefaultQueue;
    public override string Name => "Soda";

    private static string Endpoint(string path, params (string Key, string Value)[] query) => Url(Base + path,
        [("aid", "386088"), ("app_name", "luna_pc"), ("device_id", Device), ("install_id", Install),
         ("did", Device), ("iid", Install), ("device_platform", "PC"), ("device_type", "pc"),
         ("version_code", "2.1.0"), ("version_name", "2.1.0"), ..query]);

    private async Task<JsonNode?> LoadAsync(string endpoint, CancellationToken ct, HttpContent? content = null)
    {
        if (!circuit.AllowsRequest(Environment.TickCount64)) return null;
        var observed = false;
        try
        {
            return await JsonAsync(endpoint, ct, content, Base + "/", "LunaPC/2.1.0(12292405)", (status, size) =>
            {
                observed = true;
                circuit.Observe((int)status, size, Environment.TickCount64);
            });
        }
        catch when (!observed && !ct.IsCancellationRequested)
        {
            circuit.Observe(null, 0, Environment.TickCount64);
            throw;
        }
    }

    public override async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken ct)
    {
        if (await Task.Run(() => LocalMatch(track), ct).ConfigureAwait(false) is { } local)
        {
            try
            {
                var candidate = await LoadH5Async(track, local, ct, validateIdentity: true);
                if (candidate is not null) return candidate;
            }
            catch (Exception e) when (LyricsEngine.IsProviderFailure(e, ct)) { }
        }

        var selected = Rank(track, await SearchPcAsync(track, ct));
        return selected is null ? null : await LoadPcAsync(track, selected, ct, validateIdentity: true);
    }

    private SodaLocalQueueIndex.Recording? LocalMatch(Track track)
    {
        var queue = localQueue.QueueTracks();
        var selected = Rank(track, queue.Select(row => Candidate(track, "soda", row.Id, row.Title,
            row.Artist, row.Album, row.Duration, new([]))));
        return selected?.Id is { } id
            ? new(id, selected.Title, selected.Artist, selected.Duration, selected.Album)
            : localQueue.MatchEntry(track);
    }

    private async Task<LyricsCandidate?> LoadH5Async(Track track, SodaLocalQueueIndex.Recording local,
        CancellationToken ct, bool validateIdentity)
    {
        const string host = "https://beta-luna.douyin.com/";
        const string browser = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
        if (!SodaLocalQueueIndex.IsTrackId(local.Id)) return null;
        var payload = await JsonAsync(Url(host + "luna/h5/seo_track", ("track_id", local.Id), ("device_platform", "web")),
            ct, referer: host, userAgent: browser);
        if (payload is not JsonObject root || D(root["status_code"]) != 0 || root["lyric"] is not JsonObject lyric)
            return null;

        var metadata = SodaLocalQueueIndex.Objects(root["seo_track"]).Concat(SodaLocalQueueIndex.Objects(root["track"]))
            .Concat(SodaLocalQueueIndex.Objects(root)).Select(SodaLocalQueueIndex.Metadata)
            .FirstOrDefault(row => SodaLocalQueueIndex.IsTrackId(row.Id) ||
                row.Title.Length > 0 && (row.Artist.Length > 0 || row.Duration > 0));
        if (metadata is { Id.Length: > 0 } && metadata.Id != local.Id) return null;
        if (local.RequiresArtistConfirmation && metadata is not { Artist.Length: > 0 }) return null;
        var document = ParseSodaDocument(lyric);
        if (document.Lines.Count == 0) return null;
        var result = Candidate(track, "soda", local.Id, metadata is { Title.Length: > 0 } ? metadata.Title : local.Title,
            metadata is { Artist.Length: > 0 } ? metadata.Artist : local.Artist,
            metadata?.Album ?? local.Album, metadata is { Duration: > 0 } ? metadata.Duration : local.Duration, document);
        return !validateIdentity || IsAccepted(track, result) ? result : null;
    }

    private async Task<LyricsCandidate[]> SearchPcAsync(Track track, CancellationToken ct)
    {
        var search = await LoadAsync(Endpoint("/luna/pc/search/track",
            ("q", $"{track.Title} {track.Artist}"), ("cursor", ""), ("search_id", ""), ("search_method", "input")), ct);
        return Rows(search?["result_groups"]).SelectMany(group => Rows(group["data"]))
            .Where(item => S(item["meta"]?["item_type"]) == "track")
            .Select(item => item["entity"]?["track"]).OfType<JsonNode>()
            .Select(item => Song(track, item, new([]))).ToArray();
    }

    internal override async Task<IReadOnlyList<LyricsCandidate>> SearchManualAsync(Track track, CancellationToken ct)
    {
        var (results, entry) = await Task.Run(() =>
        {
            var title = TrackMatcher.NormalizedTitleFormatting(track.Title);
            var queue = localQueue.QueueTracks().Where(row => TrackMatcher.NormalizedTitleFormatting(row.Title) == title)
                .Select(row => Candidate(track, "soda", row.Id, row.Title, row.Artist, row.Album, row.Duration, new([]))).ToList();
            return (queue, localQueue.MatchEntry(track));
        }, ct).ConfigureAwait(false);
        try
        {
            if (entry is not null && results.All(row => row.Id != entry.Id) &&
                await LoadH5Async(track, entry, ct, validateIdentity: true) is { } verified)
                results.Insert(0, verified);
        }
        catch (Exception e) when (LyricsEngine.IsProviderFailure(e, ct)) { }
        try { results.AddRange(await SearchPcAsync(track, ct)); }
        catch (Exception e) when (LyricsEngine.IsProviderFailure(e, ct)) { }
        return ManualRows(results);
    }

    internal override async Task<LyricsCandidate?> LoadManualAsync(LyricsCandidate candidate, CancellationToken ct)
    {
        if (candidate.Document.Lines.Count > 0) return candidate;
        if (candidate.Id is not { Length: > 0 } id) return null;
        var track = new Track(candidate.Title, candidate.Artist, candidate.Album ?? "", candidate.Duration);
        try
        {
            if (await LoadH5Async(track, new(id, candidate.Title, candidate.Artist, candidate.Duration, candidate.Album),
                ct, validateIdentity: false) is { } result) return result;
        }
        catch (Exception e) when (LyricsEngine.IsProviderFailure(e, ct)) { }
        return await LoadPcAsync(track, candidate, ct, validateIdentity: false);
    }

    private async Task<LyricsCandidate?> LoadPcAsync(Track track, LyricsCandidate selected, CancellationToken ct,
        bool validateIdentity)
    {
        if (selected.Id is not { Length: > 0 } id) return null;
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["track_id"] = id, ["media_type"] = "track", ["queue_type"] = ""
        });
        var detail = await LoadAsync(Endpoint("/luna/pc/track_v2"), ct, content);
        if (detail?["track"] is not { } recording || S(recording["id"]) != id) return null;
        var document = ParseSodaDocument(detail["lyric"]);
        var candidate = Song(track, recording, document);
        return document.Lines.Count > 0 && (!validateIdentity || candidate.MatcherScore >= 82) ? candidate : null;
    }

    private static LyricDocument ParseSodaDocument(JsonNode? lyric)
    {
        var raw = S(lyric?["content"]);
        return S(lyric?["type"]).Equals("krc", StringComparison.OrdinalIgnoreCase)
            ? LyricParser.ParseRich(raw, true) : LyricParser.Parse(raw);
    }

    private LyricsCandidate Song(Track track, JsonNode row, LyricDocument document) =>
        Candidate(track, "soda", S(row["id"]), S(row["name"]), Artists(row["artists"]), S(row["album"]?["name"]),
                  D(row["duration"]) / 1000, document);

    public sealed class EmptyResponseCircuit
    {
        private readonly object gate = new();
        private int consecutive;
        private long blockedUntil;

        public bool AllowsRequest(long nowMs) { lock (gate) return nowMs >= blockedUntil; }

        public void Observe(int? status, int size, long nowMs)
        {
            lock (gate)
            {
                if (nowMs < blockedUntil) return;
                consecutive = status == 200 && size == 0 ? consecutive + 1 : 0;
                if (consecutive != 3) return;
                consecutive = 0;
                blockedUntil = nowMs + 30 * 60 * 1000;
            }
        }
    }
}
