using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed class LrclibSource(HttpClient client) : HttpLyricsSource(client)
{
    public override string Name => "LRCLIB";
    public override async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken)
    {
        var searchUrl = string.IsNullOrWhiteSpace(track.Artist)
            ? Url("https://lrclib.net/api/search", ("track_name", track.Title))
            : Url("https://lrclib.net/api/search", ("track_name", track.Title), ("artist_name", track.Artist));
        var search = await JsonAsync(searchUrl, cancellationToken);
        var candidates = Rows(search).Where(r => S(r["instrumental"]) != "true" && !string.IsNullOrWhiteSpace(S(r["syncedLyrics"])))
            .Select(r => Candidate(track, "lrclib", S(r["id"]), S(r["trackName"]), S(r["artistName"]), S(r["albumName"]), D(r["duration"]), LyricParser.Parse(S(r["syncedLyrics"])))).ToArray();
        if (candidates.Length == 0)
        {
            var fallbackQuery = string.IsNullOrWhiteSpace(track.Artist) ? track.Title : TrackMatcher.SearchQuery(track);
            if (!string.IsNullOrWhiteSpace(fallbackQuery))
            {
                try
                {
                    var qSearch = await JsonAsync(Url("https://lrclib.net/api/search", ("q", fallbackQuery)), cancellationToken);
                    candidates = Rows(qSearch).Where(r => S(r["instrumental"]) != "true" && !string.IsNullOrWhiteSpace(S(r["syncedLyrics"])))
                        .Select(r => Candidate(track, "lrclib", S(r["id"]), S(r["trackName"]), S(r["artistName"]), S(r["albumName"]), D(r["duration"]), LyricParser.Parse(S(r["syncedLyrics"])))).ToArray();
                }
                catch (HttpRequestException) { }
            }
        }
        if (candidates.Length == 0 && !string.IsNullOrWhiteSpace(track.Artist))
        {
            try
            {
                var direct = await JsonAsync(Url("https://lrclib.net/api/get", ("track_name", track.Title), ("artist_name", track.Artist),
                    ("album_name", track.Album), ("duration", Math.Round(track.Duration).ToString(System.Globalization.CultureInfo.InvariantCulture))), cancellationToken);
                if (S(direct["instrumental"]) != "true" && !string.IsNullOrWhiteSpace(S(direct["syncedLyrics"])))
                    candidates = [Candidate(track, "lrclib", S(direct["id"]), S(direct["trackName"]), S(direct["artistName"]), S(direct["albumName"]), D(direct["duration"]), LyricParser.Parse(S(direct["syncedLyrics"])))];
            }
            catch (HttpRequestException) { }
        }
        var bound = candidates.Where(c => TrackMatcher.AlbumMatches(c.Album, track) &&
            TrackMatcher.IdentityRejection(track, c.Title, c.Artist, c.Album, c.Duration) is null &&
            (track.Duration <= 0 || Math.Abs(c.Duration - track.Duration) <= 2)).ToArray();
        var usable = bound.Length > 0 ? bound : candidates;

        if (TrackMatcher.AllowsArtistlessLookup(track))
        {
            var artists = usable
                .Where(c => Math.Abs(c.Duration - track.Duration) <= 2)
                .Select(c => string.Join(',', TrackMatcher.ArtistGroup(c.Artist).Order()))
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (artists.Length >= 2) return null;
        }

        var topScore = usable.Length > 0 ? usable.Max(c => c.MatcherScore) : 0;
        var contenders = TrackMatcher.AllowsArtistlessLookup(track)
            ? usable.Where(c => c.MatcherScore >= 82).ToArray()
            : usable.Where(c => c.MatcherScore >= 82 && topScore - c.MatcherScore < 6).ToArray();
        var untimedDuplicates = new HashSet<LyricsCandidate>();
        foreach (var group in contenders.GroupBy(c => (TrackMatcher.ParseTitle(c.Title).Name, string.Join(',', TrackMatcher.ArtistGroup(c.Artist).Order()))))
        {
            var items = group.ToArray();
            for (var i = 0; i < items.Length; i++)
            for (var j = i + 1; j < items.Length; j++)
            {
                var a = items[i]; var b = items[j];
                var album = TrackMatcher.Normalize(a.Album ?? "");
                if (album.Length > 0 && album == TrackMatcher.Normalize(b.Album ?? "") &&
                    TrackMatcher.ParseTitle(a.Title).Versions.SetEquals(TrackMatcher.ParseTitle(b.Title).Versions) &&
                    Math.Abs(a.Duration - b.Duration) <= 1 && (a.Document.Lines.Count == 0) != (b.Document.Lines.Count == 0))
                {
                    untimedDuplicates.Add(a.Document.Lines.Count == 0 ? a : b);
                    continue;
                }
                var sameDuration = Math.Abs(items[i].Duration - items[j].Duration) <= 2;
                if (!(sameDuration && LyricsSelection.TimelinesAgree(items[i], items[j])))
                {
                    if (LyricsSelection.TimelinesConflict(items[i], items[j])) return null;
                }
            }
        }
        // Deduplicate by (title, artist) keeping best score/closest duration just like Mac LRCLIBLyricsSource
        var unique = usable.Where(c => !untimedDuplicates.Contains(c) && c.MatcherScore >= 82 && TrackMatcher.IdentityRejection(track, c.Title, c.Artist, c.Album, c.Duration) is null)
            .GroupBy(c => (TrackMatcher.ParseTitle(c.Title).Name, string.Join(',', TrackMatcher.ArtistGroup(c.Artist).Order())))
            .Select(g => g.OrderByDescending(c => TrackMatcher.AlbumMatches(c.Album, track))
                .ThenByDescending(c => c.MatcherScore)
                .ThenBy(c => Math.Abs(c.Duration - track.Duration))
                .First())
            .ToArray();
        var selected = Rank(track, unique);
        if (selected is null && TrackMatcher.AllowsArtistlessLookup(track))
        {
            var artists = unique
                .Where(c => Math.Abs(c.Duration - track.Duration) <= 2)
                .Select(c => string.Join(',', TrackMatcher.ArtistGroup(c.Artist).Order()))
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (artists.Length >= 2) return null;
        }
        return selected?.Document.Lines.Count > 0 ? selected : null;
    }
}

public sealed class NetEaseSource(HttpClient client) : HttpLyricsSource(client)
{
    public override string Name => "NetEase";

    public override Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken ct) => FetchAsync(track, ct, false);

    internal override Task<LyricsCandidate?> FetchBestEffortAsync(Track track, CancellationToken ct) => FetchAsync(track, ct, true);

    private async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken ct, bool bestEffort)
    {
        var queries = new[] { TrackMatcher.SearchQuery(track), TrackMatcher.Simplified(track.Title) }
            .Where(q => !string.IsNullOrWhiteSpace(q)).Distinct(StringComparer.Ordinal);
        foreach (var query in queries)
        {
            JsonNode? cloud = null;
            try
            {
                cloud = await NetEaseEapiHelper.PostEapiJsonAsync(this,
                    "https://interface.music.163.com/eapi/cloudsearch/pc", new Dictionary<string, string>
                    {
                        ["s"] = query, ["type"] = "1", ["limit"] = "20", ["offset"] = "0"
                    }, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidDataException) { }

            var picked = await FetchLyricsAsync(track, ReadSongs(track, cloud), bestEffort, ct);
            if (picked is not null) return picked;

            var legacy = await JsonAsync(Url("http://music.163.com/api/search/get/web",
                ("s", query), ("type", "1"), ("limit", "20"), ("offset", "0")), ct, referer: "https://music.163.com/");
            picked = await FetchLyricsAsync(track, ReadSongs(track, legacy), bestEffort, ct);
            if (picked is not null) return picked;
        }
        return null;
    }

    private LyricsCandidate[] ReadSongs(Track track, JsonNode? root) =>
        Rows(root?["result"]?["songs"]).OfType<JsonObject>().Select(row =>
            Candidate(track, "netease", S(row["id"]), S(row["name"]), Artists(row["ar"] ?? row["artists"]),
                S((row["al"] ?? row["album"])?["name"]), D(row["dt"] ?? row["duration"]) / 1000, new([])))
            .Where(song => !string.IsNullOrWhiteSpace(song.Id)).ToArray();

    private async Task<LyricsCandidate?> FetchLyricsAsync(Track track, LyricsCandidate[] songs, bool bestEffort, CancellationToken ct)
    {
        var strict = Ranked(track, songs);
        var ranked = bestEffort ? strict.Concat(BestEffortRanked(track, songs)) : strict;
        foreach (var song in ranked.DistinctBy(c => c.Id).Take(8))
        {
            var lyrics = await JsonAsync(Url("https://music.163.com/api/song/lyric/v1", ("id", song.Id!),
                ("lv", "-1"), ("yv", "-1"), ("tv", "-1")), ct, referer: "https://music.163.com/");
            if (IsPureMusicFlag(lyrics["pureMusic"]))
            {
                if (strict.Contains(song)) return song with { Evidence = LyricsEvidence.Instrumental };
                continue;
            }

            var yrc = S(lyrics["yrc"]?["lyric"]);
            var doc = string.IsNullOrWhiteSpace(yrc) ? LyricParser.Parse(S(lyrics["lrc"]?["lyric"])) : LyricParser.ParseRich(yrc, false);
            if (doc.Lines.Count == 0)
            {
                lyrics = await JsonAsync(Url("https://music.163.com/api/song/lyric", ("id", song.Id!),
                    ("lv", "-1"), ("tv", "-1"), ("kv", "-1")), ct, referer: "https://music.163.com/");
                if (IsPureMusicFlag(lyrics["pureMusic"]))
                {
                    if (strict.Contains(song)) return song with { Evidence = LyricsEvidence.Instrumental };
                    continue;
                }
                doc = LyricParser.Parse(S(lyrics["lrc"]?["lyric"]));
            }
            if (doc.Lines.Count == 0) continue;
            var candidate = song with { Document = WithTranslations(doc, S(lyrics["tlyric"]?["lyric"])) };
            if (!bestEffort || BestEffortLyricsMatcher.Score(track, candidate, requireLyrics: true) > 0)
                return candidate;
        }
        return null;
    }

    private static bool IsPureMusicFlag(JsonNode? node) =>
        (node is JsonValue jv && jv.TryGetValue<bool>(out var b) && b) ||
        string.Equals(S(node), "true", StringComparison.OrdinalIgnoreCase);
}

public sealed class QqSource(HttpClient client) : HttpLyricsSource(client)
{
    private const string SearchModule = "music.search.SearchCgiService";
    private const string MobileMethod = "DoSearchForQQMusicMobile";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public override string Name => "QQ";

    public override Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken ct) => FetchAsync(track, ct, false);

    internal override Task<LyricsCandidate?> FetchBestEffortAsync(Track track, CancellationToken ct) => FetchAsync(track, ct, true);

    private async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken ct, bool bestEffort)
    {
        foreach (var query in new[] { TrackMatcher.SearchQuery(track), track.Title + " " + track.Artist,
            TrackMatcher.Simplified(track.Title), track.Title }.Distinct(StringComparer.Ordinal))
        {
            try
            {
                var mobile = new Dictionary<string, object>
                {
                    ["comm"] = new { ct = "11", v = "13020508", tmeLoginType = "0", tmeLoginMethod = "0" },
                    ["music.search.SearchCgiService.DoSearchForQQMusicMobile"] = new
                    {
                        module = SearchModule,
                        method = MobileMethod,
                        param = new
                        {
                            query,
                            highlight = 1,
                            searchid = string.Empty,
                            sub_searchid = 0,
                            search_type = 0,
                            nqc_flag = 0,
                            sin = 0,
                            ein = 30,
                            page_num = 1,
                            num_per_page = 20,
                            cat = 2,
                            grp = 1,
                            remoteplace = string.Empty,
                            from = string.Empty,
                            multi_zhida = 1,
                            sem = 0,
                            related_data = string.Empty,
                            ambi_data = string.Empty
                        }
                    }
                };
                var json = await JsonAsync("https://u6.y.qq.com/cgi-bin/musicu.fcg", ct,
                    SearchContent(mobile, "application/x-www-form-urlencoded"), "https://y.qq.com/", "QQMusic 13020508(android)");
                var picked = await FetchLyricsAsync(track, ParseMobileSongs(track, json), bestEffort, ct);
                if (picked is not null) return picked;
            }
            catch (Exception) when (!ct.IsCancellationRequested) { }

            var desktop = new
            {
                comm = new { ct = 19, cv = "1859", uin = "0" },
                req_1 = new
                {
                    method = "DoSearchForQQMusicDesktop", module = SearchModule,
                    param = new { grp = 1, num_per_page = 20, page_num = 1, query, search_type = 0 }
                }
            };
            var response = await JsonAsync("https://u.y.qq.com/cgi-bin/musicu.fcg", ct,
                SearchContent(desktop, "application/json"), "https://y.qq.com/");
            var songs = ParseMobileSongs(track, response);
            if (!bestEffort && Ranked(track, songs).Count == 0) continue;
            var result = await FetchLyricsAsync(track, songs, bestEffort, ct);
            if (result is not null || !bestEffort) return result;
        }
        return null;
    }

    private static StringContent SearchContent<T>(T body, string mediaType)
    {
        var content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType);
        return content;
    }

    internal static IReadOnlyList<LyricsCandidate> ParseMobileSongs(Track track, JsonNode? root)
    {
        var response = root?["req_1"] ?? root?[$"{SearchModule}.{MobileMethod}"] ?? root;
        var body = response?["data"]?["body"] ?? response?["body"] ?? response;
        var rows = body?["item_song"] ?? body?["song"]?["list"];
        return Flatten(rows).Select(row =>
        {
            var title = StripHighlight(S(row["title"] ?? row["name"]));
            var artist = StripHighlight(Artists(row["singer"]));
            var album = StripHighlight(S(row["album"]?["name"] ?? row["album"]?["title"]));
            var duration = D(row["interval"]);
            return new LyricsCandidate("QQ", "qq", S(row["mid"]), title, artist, album, duration,
                new([]), TrackMatcher.Score(track, title, artist, duration));
        }).Where(song => !string.IsNullOrWhiteSpace(song.Id) && !string.IsNullOrWhiteSpace(song.Title))
          .DistinctBy(song => song.Id).ToArray();

        static IEnumerable<JsonObject> Flatten(JsonNode? items)
        {
            foreach (var row in Rows(items).OfType<JsonObject>())
            {
                yield return row;
                foreach (var member in Flatten(row["grp"])) yield return member;
            }
        }
    }

    private static string StripHighlight(string value) =>
        WebUtility.HtmlDecode(value.Replace("<em>", "", StringComparison.OrdinalIgnoreCase)
            .Replace("</em>", "", StringComparison.OrdinalIgnoreCase));

    private async Task<LyricsCandidate?> FetchLyricsAsync(Track track, IReadOnlyList<LyricsCandidate> songs,
        bool bestEffort, CancellationToken ct)
    {
        var strict = Ranked(track, songs);
        var ranked = bestEffort ? strict.Concat(BestEffortRanked(track, songs)) : strict;
        foreach (var song in ranked.DistinctBy(c => c.Id).Take(8))
        {
            var lyrics = await JsonAsync(Url("https://c.y.qq.com/lyric/fcgi-bin/fcg_query_lyric_new.fcg", ("callback", "MusicJsonCallback_lrc"),
                ("songmid", song.Id!), ("g_tk", "5381"), ("jsonpCallback", "MusicJsonCallback_lrc"), ("format", "jsonp"),
                ("loginUin", "0"), ("hostUin", "0"), ("inCharset", "utf8"), ("outCharset", "utf8"),
                ("notice", "0"), ("platform", "yqq"), ("needNewCode", "0")), ct, referer: "https://c.y.qq.com/");
            var doc = LyricParser.Parse(DecodeLyric(lyrics["lyric"]));
            if (doc.Lines.Count == 0) continue;
            var candidate = song with { Document = WithTranslations(doc, DecodeLyric(lyrics["trans"])) };
            if (!bestEffort || BestEffortLyricsMatcher.Score(track, candidate, requireLyrics: true) > 0)
                return candidate;
        }
        return null;
    }

    private static string DecodeLyric(JsonNode? node)
    {
        var raw = WebUtility.HtmlDecode(S(node));
        if (raw.Contains('[')) return raw;
        try { return WebUtility.HtmlDecode(Encoding.UTF8.GetString(Convert.FromBase64String(raw))); }
        catch (FormatException) { return ""; }
    }
}

public sealed class SodaSource(HttpClient client) : HttpLyricsSource(client)
{
    private const string Base = "https://api.qishui.com";
    private static readonly string Device = $"738{Random.Shared.Next(10000000, 100000000)}{Random.Shared.Next(10000000, 100000000)}";
    private static readonly string Install = $"739{Random.Shared.Next(10000000, 100000000)}{Random.Shared.Next(10000000, 100000000)}";
    private static readonly EmptyResponseCircuit Circuit = new();
    public override string Name => "Soda";

    private async Task<JsonNode?> LoadAsync(string endpoint, CancellationToken ct, string? userAgent = null)
    {
        if (!Circuit.AllowsRequest(Environment.TickCount64)) return null;
        var observed = false;
        try
        {
            return await JsonAsync(endpoint, ct, referer: "https://music.douyin.com/", userAgent: userAgent,
                observe: (status, size) =>
                {
                    observed = true;
                    Circuit.Observe((int)status, size, Environment.TickCount64);
                });
        }
        catch when (!observed && !ct.IsCancellationRequested)
        {
            Circuit.Observe(null, 0, Environment.TickCount64);
            throw;
        }
    }

    public override Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken ct) => FetchAsync(track, ct, false);

    internal override Task<LyricsCandidate?> FetchBestEffortAsync(Track track, CancellationToken ct) => FetchAsync(track, ct, true);

    private async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken ct, bool bestEffort)
    {
        var search = await LoadAsync(Url(Base + "/luna/search/track",
            ("aid", "386088"), ("app_name", "luna"), ("package", "com.luna.music"),
            ("device_platform", "android"), ("os", "android"), ("device_type", "ABR-AL80"), ("os_version", "15"),
            ("version_code", "100198030"), ("version_name", "19.8.0"), ("device_id", Device), ("iid", Install),
            ("q", TrackMatcher.SearchQuery(track)), ("cursor", "0"), ("count", "20")), ct,
            "com.luna.music/100198030 (Linux; U; Android 15; ABR-AL80)");
        var matches = Rows(search?["result_groups"]).SelectMany(group => Rows(group["data"]))
            .Select(item => item["entity"]?["track_wrapper"]?["track"] ?? item["entity"]?["track"])
            .OfType<JsonObject>()
            .Select(item => Song(track, item, new([])))
            .Where(song => !string.IsNullOrWhiteSpace(song.Id)).ToArray();
        var strict = Ranked(track, matches);
        var ranked = bestEffort ? strict.Concat(BestEffortRanked(track, matches)) : strict.Take(1);
        foreach (var selected in ranked.DistinctBy(c => c.Id).Take(3))
        {
            var detail = await LoadAsync(Url("https://beta-luna.douyin.com/luna/h5/seo_track",
                ("track_id", selected.Id!), ("device_platform", "web")), ct);
            if ((detail?["seo_track"]?["track"] ?? detail?["track"]) is not { } recording || S(recording["id"]) != selected.Id) continue;
            var lyric = detail?["seo_track"]?["lyric"] ?? detail?["lyric"];
            var raw = lyric is JsonObject ? S(lyric["content"]) : S(lyric);
            var document = LyricParser.Parse(raw);
            if (document.Lines.Count == 0)
                document = LyricParser.ParseRich(raw, true);
            var candidate = Song(track, recording, document);
            if (document.Lines.Count > 0 && (bestEffort
                ? BestEffortLyricsMatcher.Score(track, candidate, requireLyrics: true) >= 55
                : candidate.MatcherScore >= 82)) return candidate;
        }
        return null;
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
