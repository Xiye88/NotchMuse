using System.IO;
using System.Net.Http;
using System.Text.Json;
using NotchMuse.Core;
using NotchMuse.Sources;
using Xunit;

namespace NotchMuse.Tests;

public sealed class PrecisionVectorsTests
{
    private static JsonDocument Load() => JsonDocument.Parse(File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "matcher_regression_vectors.json")));

    private static string Text(JsonElement row, string field) => row.GetProperty(field).GetString()!;

    private static IEnumerable<JsonElement> Extended(JsonDocument fixture, string section) =>
        fixture.RootElement.TryGetProperty("parityExtension", out var extension)
            ? extension.GetProperty(section).EnumerateArray() : [];

    [Fact]
    public void PlayerAndBrowserVectors()
    {
        using var fixture = Load();
        foreach (var row in fixture.RootElement.GetProperty("players").EnumerateArray().Concat(Extended(fixture, "players")))
        {
            var youtube = row.TryGetProperty("youtube", out var video) && video.GetBoolean();
            var actual = MediaMetadataSanitizer.Clean(new Track(Text(row, "title"), Text(row, "artist"), "", 200, IsMusicVideo: youtube));
            Assert.Equal(Text(row, "expectedTitle"), actual.Title);
            Assert.Equal(Text(row, "expectedArtist"), actual.Artist);
            Assert.Equal(row.TryGetProperty("lookupTitle", out var query) ? query.GetString() : null, actual.LyricsLookup?.Title);
            Assert.Equal(row.TryGetProperty("lookupArtist", out var credit) ? credit.GetString() : null, actual.LyricsLookup?.Artist);
            if (row.TryGetProperty("webPlatform", out var web))
                Assert.Equal(web.GetString(), actual.Platform);
            if (row.TryGetProperty("windowsAppIds", out var appIds))
                foreach (var appId in appIds.EnumerateArray())
                    Assert.Equal("soda", PlayerCatalog.Identify(appId.GetString()!)?.Id);
        }
        foreach (var row in fixture.RootElement.GetProperty("instrumentalTitles").EnumerateArray())
        {
            var album = row.TryGetProperty("album", out var value) ? value.GetString()! : "";
            var track = new Track(Text(row, "title"), "Artist", album, 200);
            Assert.Equal(row.GetProperty("blocked").GetBoolean(),
                LyricsSelection.Select([], track).Reason == "instrumental_recording");
        }
        foreach (var row in fixture.RootElement.GetProperty("browser").EnumerateArray())
            Assert.Equal(row.GetProperty("blocked").GetBoolean(),
                MediaMetadataSanitizer.IsLikelyNonMusicBrowserEvent(Text(row, "title"), row.GetProperty("duration").GetDouble(), Text(row, "artist")));
    }

    [Fact]
    public void MatcherVectors()
    {
        using var fixture = Load();
        foreach (var row in fixture.RootElement.GetProperty("matcher").EnumerateArray().Concat(Extended(fixture, "matcher")))
        {
            var track = new Track(Text(row, "title"), Text(row, "artist"), "", row.GetProperty("duration").GetDouble(),
                                  IsMusicVideo: row.GetProperty("video").GetBoolean());
            var candidates = row.GetProperty("candidates").EnumerateArray().Select((candidate, index) =>
            {
                var title = Text(candidate, "title");
                var artist = Text(candidate, "artist");
                var duration = candidate.GetProperty("duration").GetDouble();
                var score = TrackMatcher.Score(track, title, artist, duration);
                if (candidate.TryGetProperty("score", out var expectedScore))
                    Assert.Equal(expectedScore.GetInt32(), score);
                return new LyricsCandidate("test", "test", index.ToString(), title, artist, null, duration,
                    new LyricDocument([]), score);
            }).ToArray();
            if (row.TryGetProperty("queryContains", out var term))
                Assert.Contains(term.GetString()!, TrackMatcher.SearchQuery(track));
            var winner = Probe.Choose(track, candidates);
            var expected = row.GetProperty("winner");
            Assert.True((expected.ValueKind == JsonValueKind.Null ? winner is null : winner?.Id == expected.GetInt32().ToString()),
                Text(row, "name"));
        }
    }

    [Fact]
    public void SodaTitleFormattingVectors()
    {
        using var fixture = Load();
        foreach (var row in fixture.RootElement.GetProperty("sodaTitleFormatting").EnumerateArray())
            Assert.Equal(Text(row, "expected"), TrackMatcher.NormalizedTitleFormatting(Text(row, "title")));
    }

    [Fact]
    public void SodaCircuitVector()
    {
        using var fixture = Load();
        var row = fixture.RootElement.GetProperty("soda");
        var statuses = row.GetProperty("httpStatuses");
        var counts = row.GetProperty("bodySizes");
        var blocked = row.GetProperty("blocked");
        var circuit = new SodaSource.EmptyResponseCircuit();
        for (var i = 0; i < statuses.GetArrayLength(); i++)
        {
            circuit.Observe(statuses[i].GetInt32(), counts[i].GetInt32(), i * 1000L);
            Assert.Equal(!blocked[i].GetBoolean(), circuit.AllowsRequest(i * 1000L));
        }
        var expires = (blocked.GetArrayLength() - 1 + row.GetProperty("ttlSeconds").GetInt64()) * 1000;
        Assert.False(circuit.AllowsRequest(expires - 1));
        Assert.True(circuit.AllowsRequest(expires));
    }

    [Fact]
    public void VideoSelectionVector()
    {
        using var fixture = Load();
        var row = fixture.RootElement.GetProperty("selection");
        double Duration(string name) => row.GetProperty(name).GetDouble();
        var track = new Track("Twenty January", "An Artist", "", Duration("videoDuration"),
                              Platform: "youtube", IsMusicVideo: true);
        var lines = row.GetProperty("times").EnumerateArray().Zip(row.GetProperty("lines").EnumerateArray(),
            (time, text) => new LyricLine(time.GetDouble(), text.GetString()!)).ToArray();
        LyricsCandidate Source(string name, string platform, double duration, string? id = "recording") =>
            new(name, platform, id, track.Title, track.Artist, null, duration,
                new LyricDocument(lines), TrackMatcher.Score(track, track.Title, track.Artist, duration));
        var a = Source("QQ", "qq", Duration("referenceDuration"));
        var b = Source("NetEase", "netease", Duration("matchingAudioDuration"));
        var other = Source("LRCLIB", "lrclib", Duration("distractorDuration"));
        var selected = LyricsSelection.Select([a, b, other], track).Winner;
        Assert.NotNull(selected);
        Assert.InRange(selected.Duration, Duration("referenceDuration") - 3, Duration("referenceDuration") + 3);
        var lone = Source("LRCMux", "musixmatch", Duration("referenceDuration"), null);
        Assert.Null(LyricsSelection.Select([lone], track).Winner);
    }

    [Fact]
    public void Round3SelectionVectors()
    {
        using var fixture = Load();
        var set = fixture.RootElement.GetProperty("round3");
        var documents = set.GetProperty("documents");
        var failures = new List<string>();
        foreach (var row in set.GetProperty("cases").EnumerateArray().Concat(Extended(fixture, "selection")))
        {
            var name = Text(row, "name");
            var isVideo = row.TryGetProperty("video", out var video) && video.GetBoolean();
            var verifiedId = row.TryGetProperty("verifiedNetEaseID", out var id) ? id.GetString() : null;
            var track = new Track(Text(row, "title"), Text(row, "artist"),
                row.TryGetProperty("album", out var album) ? album.GetString()! : "",
                row.GetProperty("duration").GetDouble(), IsMusicVideo: isVideo,
                Platform: row.TryGetProperty("platform", out var platform) ? platform.GetString()! : isVideo ? "youtube" : "apple",
                NativeId: verifiedId);
            var candidates = row.GetProperty("candidates").EnumerateArray().Select(item =>
            {
                var provider = Text(item, "provider");
                var lines = documents.GetProperty(Text(item, "document")).EnumerateArray()
                    .Select(line => new LyricLine(line[0].GetDouble(), line[1].GetString()!)).ToArray();
                var duration = item.GetProperty("duration").GetDouble();
                var verified = provider == "NetEase" && verifiedId is not null;
                return new LyricsCandidate(provider, Text(item, "platform"), verified ? verifiedId : provider == "LRCMux" ? null : provider,
                    track.Title, track.Artist, item.TryGetProperty("album", out var release) ? release.GetString() : null,
                    duration, new LyricDocument(lines), TrackMatcher.Score(track, track.Title, track.Artist, duration),
                    LiveIdentityVerified: verified);
            }).ToArray();
            var decision = LyricsSelection.Select(candidates, track);
            if ((!row.TryGetProperty("checkWinner", out var checkWinner) || checkWinner.GetBoolean()) &&
                decision.Winner?.Provider != row.GetProperty("winner").GetString())
                failures.Add($"{name}: {decision.Winner?.Provider ?? decision.Reason}");
            if (row.TryGetProperty("reason", out var reason) && reason.GetString() != decision.Reason)
                failures.Add($"{name}: expected {reason.GetString()}, got {decision.Reason}");
            if (row.TryGetProperty("agrees", out var agrees) &&
                LyricsSelection.TimelinesAgree(candidates[0], candidates[1], allowPrimaryBody: true) != agrees.GetBoolean())
                failures.Add($"{name}: timeline comparison");
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    [Fact]
    public async Task LrclibFallbackVectors()
    {
        using var fixture = Load();
        foreach (var row in fixture.RootElement.GetProperty("lrclibFallback").EnumerateArray())
        {
            using var client = new HttpClient(new FrozenResponse(Text(row, "response")));
            var track = new Track("Golden Example", "Example Singer", "Golden Release", 180);
            var result = await new LrclibSource(client).FetchAsync(track, CancellationToken.None);
            Assert.True((result is not null && result.Document.Lines.Count > 0 ? result.Id : null) ==
                row.GetProperty("winner").GetString(), Text(row, "name"));
        }
    }

    [Fact]
    public void LyricParserVectors()
    {
        using var fixture = Load();
        foreach (var row in Extended(fixture, "lyric_parser"))
        {
            var format = Text(row, "format");
            var raw = Text(row, "raw");
            var doc = format == "lrc" ? LyricParser.Parse(raw) : LyricParser.ParseRich(raw, format == "krc");
            Assert.Equal(row.GetProperty("texts").EnumerateArray().Select(x => x.GetString()), doc.Normalized.Select(l => l.Text));
            Assert.Equal(row.GetProperty("times").EnumerateArray().Select(x => x.GetDouble()), doc.Normalized.Select(l => l.Start));
            Assert.Equal(row.GetProperty("words").EnumerateArray().Select(x => x.GetDouble()),
                doc.Normalized.SelectMany(l => l.Words ?? []).Select(w => w.Start));
            Assert.Equal(row.GetProperty("backward").GetBoolean(), doc.HasTimingAnomaly);
        }
    }

    [Fact]
    public async Task ProviderParsingVectors()
    {
        using var fixture = Load();
        foreach (var row in Extended(fixture, "provider_parsing"))
        {
            var track = new Track("Song", "Artist", "", row.TryGetProperty("duration", out var d) ? d.GetDouble() : 200);
            var response = Text(row, "response");
            var kind = Text(row, "kind");
            var expected = row.GetProperty("winner").GetString();
            var paths = new List<string>();
            using var client = new HttpClient(new RoutedResponse(request =>
            {
                var path = request.RequestUri!.AbsolutePath;
                paths.Add(path);
                if (path.EndsWith("fcg_play_single_song.fcg"))
                    Assert.Equal("https://c.y.qq.com/", request.Headers.Referrer?.AbsoluteUri);
                if (path.Contains("/api/song/lyric"))
                    Assert.Equal($"?id={expected}", request.RequestUri.Query.Split('&')[0]);
                return (kind, path) switch
                {
                    ("netease", "/api/search/get") or ("lrclib", "/api/search") or
                    ("kugouSong", "/api/v3/search/song") or ("kugouLyrics", "/search") or
                    ("qq", "/splcloud/fcgi-bin/smartbox_new.fcg") => response,
                    ("qq", "/v8/fcg-bin/fcg_play_single_song.fcg") or ("kugouLyrics", "/api/v3/search/song") => Text(row, "detail"),
                    ("qq", "/cgi-bin/musicu.fcg") => "{}",
                    ("qq", "/lyric/fcgi-bin/fcg_query_lyric_new.fcg") or ("netease", "/api/song/lyric/v1") =>
                        """{"code":200,"lyric":"[00:20]A phrase from the song","lrc":{"lyric":"[00:20]A phrase from the song"}}""",
                    _ => throw new InvalidOperationException($"Unexpected path for {Text(row, "name")}: {path}")
                };
            }));
            ILyricsSource source = kind switch
            {
                "netease" => new NetEaseSource(client),
                "qq" => new QqSource(client),
                "lrclib" => new LrclibSource(client),
                _ => new KugouSource(client)
            };
            var chosen = await source.FetchAsync(track, CancellationToken.None);
            Assert.True(chosen?.Id == expected, $"{Text(row, "name")}: {chosen?.Id ?? "no candidate"}");
            if (kind == "netease")
                Assert.Equal(expected is null ? 0 : 1, paths.Count(path => path.Contains("/api/song/lyric")));
            if (kind == "qq")
                Assert.Equal(expected is null, paths.Contains("/cgi-bin/musicu.fcg"));
            if (kind == "kugouSong")
                Assert.Single(paths);
            if (kind == "kugouLyrics")
                Assert.Equal(new[] { "/api/v3/search/song", "/search" }, paths);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void UnknownDurationRequiresRecordingEvidence(double duration)
    {
        var track = new Track("Song", "Artist", "", duration);
        var doc = new LyricDocument(Enumerable.Range(0, 12).Select(i => new LyricLine(5 + i * 12, $"A vocal anchor {i}")).ToArray());
        var a = new LyricsCandidate("QQ", "qq", "qq-id", track.Title, track.Artist, "Release", 200, doc, 85);
        var b = a with { Provider = "LRCLIB", Platform = "lrclib", Duration = 202 };
        var other = a with { Provider = "NetEase", Platform = "netease", Duration = 204, Album = "Other" };

        Assert.Equal(85, TrackMatcher.Score(track, track.Title, track.Artist, 200));
        Assert.Equal(82, TrackMatcher.Score(track, track.Title, track.Artist + ", Guest", 200));
        Assert.Equal(0, TrackMatcher.Score(track, "Song (Live)", track.Artist, 200));
        Assert.Equal("unknown_duration_unverified", LyricsSelection.Select([a], track).Reason);
        Assert.Equal("unknown_duration_unverified", LyricsSelection.Select([a, b with { Platform = a.Platform }], track).Reason);
        var consensus = LyricsSelection.Select([a, b], track);
        Assert.NotNull(consensus.Winner);
        Assert.Equal(consensus.Winner.Duration, consensus.EstimatedDuration);
        Assert.Equal(DurationSource.EstimatedFromLyrics, consensus.DurationSource);
        Assert.Equal("unknown_duration_ambiguous", LyricsSelection.Select([a, b, other], track).Reason);
        Assert.Null(Probe.Choose(track, [a, other]));
        Assert.NotNull(LyricsSelection.Select([a, b, other], track with { Album = "Release" }).Winner);
        Assert.Equal(a, LyricsSelection.Select([a], track with { Platform = "qq" }).Winner);
        Assert.Equal(a, LyricsSelection.Select([a], track with { Platform = "qq", NativeId = a.Id }).Winner);
        Assert.Null(LyricsSelection.Select([a], track with { Platform = "qq", Album = "Wrong release" }).Winner);
        Assert.Equal("timeline_out_of_recording", LyricsSelection.Rejection(a with { Document = new([new(209, "Vocal phrase")]) }, track));
        Assert.Equal("duration_risk", LyricsSelection.Rejection(a with { Duration = 206 }, track with { Duration = 200 }));
        Assert.Equal(DurationSource.PlayerReported, LyricsSelection.Select([a], track with { Duration = 200 }).DurationSource);
    }

    private sealed class RoutedResponse(Func<HttpRequestMessage, string> response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(response(request)) });
    }

    private sealed class FrozenResponse(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(body) });
    }

    private sealed class Probe(HttpClient client) : HttpLyricsSource(client)
    {
        public override string Name => "test";
        public override Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken ct) => Task.FromResult<LyricsCandidate?>(null);
        public static LyricsCandidate? Choose(Track track, LyricsCandidate[] candidates) => Rank(track, candidates);
    }
}
