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

    [Fact]
    public void PlayerAndBrowserVectors()
    {
        using var fixture = Load();
        foreach (var row in fixture.RootElement.GetProperty("players").EnumerateArray())
        {
            var youtube = row.TryGetProperty("youtube", out var video) && video.GetBoolean();
            var actual = MediaMetadataSanitizer.Clean(new Track(Text(row, "title"), Text(row, "artist"), "", 200, IsMusicVideo: youtube), splitGeneric: true);
            Assert.Equal(Text(row, "expectedTitle"), actual.Title);
            Assert.Equal(Text(row, "expectedArtist"), actual.Artist);
            Assert.Equal(row.TryGetProperty("lookupTitle", out var query) ? query.GetString() : null, actual.LyricsLookup?.Title);
            Assert.Equal(row.TryGetProperty("lookupArtist", out var credit) ? credit.GetString() : null, actual.LyricsLookup?.Artist);
        }
        foreach (var row in fixture.RootElement.GetProperty("instrumentalTitles").EnumerateArray())
            Assert.Equal(row.GetProperty("blocked").GetBoolean(), LyricsSelection.IsExplicitInstrumental(Text(row, "title")));
        foreach (var row in fixture.RootElement.GetProperty("browser").EnumerateArray())
            Assert.Equal(row.GetProperty("blocked").GetBoolean(),
                MediaMetadataSanitizer.IsLikelyNonMusicBrowserEvent(Text(row, "title"), row.GetProperty("duration").GetDouble()));
    }

    [Fact]
    public void MatcherVectors()
    {
        using var fixture = Load();
        foreach (var row in fixture.RootElement.GetProperty("matcher").EnumerateArray())
        {
            var track = new Track(Text(row, "title"), Text(row, "artist"), "", row.GetProperty("duration").GetDouble(),
                                  IsMusicVideo: row.GetProperty("video").GetBoolean());
            var candidates = row.GetProperty("candidates").EnumerateArray().Select((candidate, index) =>
            {
                var title = Text(candidate, "title");
                var artist = Text(candidate, "artist");
                var duration = candidate.GetProperty("duration").GetDouble();
                return new LyricsCandidate("test", "test", index.ToString(), title, artist, null, duration,
                    new LyricDocument([]), TrackMatcher.Score(track, title, artist, duration));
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
        foreach (var row in set.GetProperty("cases").EnumerateArray())
        {
            var name = Text(row, "name");
            var isVideo = row.TryGetProperty("video", out var video) && video.GetBoolean();
            var track = new Track(Text(row, "title"), Text(row, "artist"),
                row.TryGetProperty("album", out var album) ? album.GetString()! : "",
                row.GetProperty("duration").GetDouble(), IsMusicVideo: isVideo, Platform: isVideo ? "youtube" : "apple");
            var candidates = row.GetProperty("candidates").EnumerateArray().Select(item =>
            {
                var provider = Text(item, "provider");
                var lines = documents.GetProperty(Text(item, "document")).EnumerateArray()
                    .Select(line => new LyricLine(line[0].GetDouble(), line[1].GetString()!)).ToArray();
                var duration = item.GetProperty("duration").GetDouble();
                return new LyricsCandidate(provider, Text(item, "platform"), provider == "LRCMux" ? null : provider,
                    track.Title, track.Artist, item.TryGetProperty("album", out var release) ? release.GetString() : null,
                    duration, new LyricDocument(lines), TrackMatcher.Score(track, track.Title, track.Artist, duration));
            }).ToArray();
            var decision = LyricsSelection.Select(candidates, track);
            if ((!row.TryGetProperty("checkWinner", out var checkWinner) || checkWinner.GetBoolean()) &&
                decision.Winner?.Provider != row.GetProperty("winner").GetString())
                failures.Add($"{name}: {decision.Winner?.Provider ?? decision.Reason}");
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
