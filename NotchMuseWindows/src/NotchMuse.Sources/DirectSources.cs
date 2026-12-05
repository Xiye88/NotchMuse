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
    public override async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken)
    {
        var queries = new[] { TrackMatcher.SearchQuery(track), TrackMatcher.Simplified(track.Title) }
            .Where(q => !string.IsNullOrWhiteSpace(q))
            .Distinct(StringComparer.Ordinal);
        foreach (var query in queries)
        {
            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["s"] = query, ["type"] = "1", ["limit"] = "20", ["offset"] = "0"
            });
            var json = await JsonAsync("https://music.163.com/api/cloudsearch/pc", cancellationToken, content, "https://music.163.com/");
            var cloudCandidates = Rows(json["result"]?["songs"]).Select(r =>
            {
                var original = r["originSongSimpleData"];
                var title = string.IsNullOrWhiteSpace(S(original?["name"])) ? S(r["name"]) : S(original?["name"]);
                var artists = Rows(original?["artists"]).Any() ? Artists(original?["artists"]) : Artists(r["ar"]);
                var album = string.IsNullOrWhiteSpace(S(original?["albumMeta"]?["name"])) ? S(r["al"]?["name"]) : S(original?["albumMeta"]?["name"]);
                return Candidate(track, "netease", S(r["id"]), title, artists, album, D(r["dt"]) / 1000, new([]));
            });
            foreach (var song in Ranked(track, cloudCandidates).Take(8))
            {
                var lyrics = await JsonAsync(Url("https://music.163.com/api/song/lyric/v1", ("id", song.Id!), ("lv", "-1"), ("yv", "-1"), ("tv", "-1")), cancellationToken, referer: "https://music.163.com/");
                if (IsPureMusicFlag(lyrics["pureMusic"]))
                    return song with { Document = new([]), Evidence = LyricsEvidence.Instrumental };

                var yrc = S(lyrics["yrc"]?["lyric"]);
                var doc = string.IsNullOrWhiteSpace(yrc) ? LyricParser.Parse(S(lyrics["lrc"]?["lyric"])) : LyricParser.ParseRich(yrc, false);
                if (doc.Lines.Count == 0)
                {
                    lyrics = await JsonAsync(Url("https://music.163.com/api/song/lyric", ("id", song.Id!), ("lv", "-1"), ("tv", "-1"), ("kv", "-1")), cancellationToken, referer: "https://music.163.com/");
                    if (IsPureMusicFlag(lyrics["pureMusic"]))
                        return song with { Document = new([]), Evidence = LyricsEvidence.Instrumental };
                    doc = LyricParser.Parse(S(lyrics["lrc"]?["lyric"]));
                }
                if (doc.Lines.Count == 0) continue;
                var translations = LyricParser.Parse(S(lyrics["tlyric"]?["lyric"])).Normalized;
                doc = doc with { Lines = doc.Lines.Select(l =>
                {
                    var matches = translations.Where(t => Math.Abs(t.Start - (l.Start - doc.Offset)) <= .45).ToArray();
                    return matches.Length == 1 && doc.Normalized.Count(o => Math.Abs(o.Start - matches[0].Start) <= .45) == 1 ? l with { Translation = matches[0].Text } : l;
                }).ToArray() };
                return song with { Document = doc };
            }
        }
        return null;
    }

    private static bool IsPureMusicFlag(System.Text.Json.Nodes.JsonNode? node) =>
        (node is System.Text.Json.Nodes.JsonValue jv && jv.TryGetValue<bool>(out var b) && b) ||
        string.Equals(S(node), "true", StringComparison.OrdinalIgnoreCase);
}

public sealed class QqSource(HttpClient client) : HttpLyricsSource(client)
{
    public override string Name => "QQ";
    public override async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken)
    {
        IReadOnlyList<LyricsCandidate> songs = [];
        foreach (var query in new[] { TrackMatcher.SearchQuery(track), track.Title + " " + track.Artist, TrackMatcher.Simplified(track.Title), track.Title }.Distinct())
        {
            var body = new { comm = new { ct = 19, cv = "1859", uin = "0" }, req_1 = new { method = "DoSearchForQQMusicDesktop", module = "music.search.SearchCgiService", param = new { grp = 1, num_per_page = 20, page_num = 1, query, search_type = 0 } } };
            var content = new StringContent(JsonSerializer.Serialize(body,
                new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), Encoding.UTF8);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
            var json = await JsonAsync("https://u.y.qq.com/cgi-bin/musicu.fcg", cancellationToken, content, "https://y.qq.com/");
            songs = Ranked(track, Rows(json["req_1"]?["data"]?["body"]?["song"]?["list"]).Select(r => Candidate(track, "qq", S(r["mid"]), S(r["title"]), Artists(r["singer"]), S(r["album"]?["name"]), D(r["interval"]), new([]))));
            if (songs.Count > 0) break;
        }
        foreach (var song in songs.Take(8))
        {
            var lyrics = await JsonAsync(Url("https://c.y.qq.com/lyric/fcgi-bin/fcg_query_lyric_new.fcg", ("callback", "MusicJsonCallback_lrc"),
                ("songmid", song.Id!), ("g_tk", "5381"), ("jsonpCallback", "MusicJsonCallback_lrc"), ("format", "jsonp"),
                ("loginUin", "0"), ("hostUin", "0"), ("inCharset", "utf8"), ("outCharset", "utf8"),
                ("notice", "0"), ("platform", "yqq"), ("needNewCode", "0")), cancellationToken, referer: "https://c.y.qq.com/");
            var raw = WebUtility.HtmlDecode(S(lyrics["lyric"]));
            if (!raw.Contains('[')) { try { raw = Encoding.UTF8.GetString(Convert.FromBase64String(raw)); } catch (FormatException) { continue; } }
            var doc = LyricParser.Parse(raw);
            if (doc.Lines.Count > 0) return song with { Document = doc };
        }
        return null;
    }
}

public sealed class SodaSource(HttpClient client) : HttpLyricsSource(client)
{
    private const string Base = "https://api.qishui.com";
    private static readonly string Device = $"738{Random.Shared.Next(10000000, 100000000)}{Random.Shared.Next(10000000, 100000000)}";
    private static readonly string Install = $"739{Random.Shared.Next(10000000, 100000000)}{Random.Shared.Next(10000000, 100000000)}";
    private static readonly EmptyResponseCircuit Circuit = new();
    public override string Name => "Soda";

    private static string Endpoint(string path, params (string Key, string Value)[] query) => Url(Base + path,
        [("aid", "386088"), ("app_name", "luna_pc"), ("device_id", Device), ("install_id", Install),
         ("did", Device), ("iid", Install), ("device_platform", "PC"), ("device_type", "pc"),
         ("version_code", "2.1.0"), ("version_name", "2.1.0"), ..query]);

    private async Task<JsonNode?> LoadAsync(string endpoint, CancellationToken ct, HttpContent? content = null)
    {
        if (!Circuit.AllowsRequest(Environment.TickCount64)) return null;
        var observed = false;
        try
        {
            return await JsonAsync(endpoint, ct, content, Base + "/", "LunaPC/2.1.0(12292405)", (status, size) =>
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

    public override async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken ct)
    {
        var search = await LoadAsync(Endpoint("/luna/pc/search/track",
            ("q", $"{track.Title} {track.Artist}"), ("cursor", ""), ("search_id", ""), ("search_method", "input")), ct);
        var matches = Rows(search?["result_groups"]).SelectMany(group => Rows(group["data"]))
            .Where(item => S(item["meta"]?["item_type"]) == "track")
            .Select(item => item["entity"]?["track"]).OfType<JsonNode>()
            .Select(item => Song(track, item, new([])));
        var selected = Rank(track, matches);
        if (selected?.Id is not { Length: > 0 } id) return null;

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["track_id"] = id, ["media_type"] = "track", ["queue_type"] = ""
        });
        var detail = await LoadAsync(Endpoint("/luna/pc/track_v2"), ct, content);
        if (detail?["track"] is not { } recording || S(recording["id"]) != id) return null;
        var lyric = detail["lyric"];
        var raw = S(lyric?["content"]);
        var document = S(lyric?["type"]).Equals("krc", StringComparison.OrdinalIgnoreCase)
            ? LyricParser.ParseRich(raw, true) : LyricParser.Parse(raw);
        var candidate = Song(track, recording, document);
        return candidate.MatcherScore >= 82 && document.Lines.Count > 0 ? candidate : null;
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
