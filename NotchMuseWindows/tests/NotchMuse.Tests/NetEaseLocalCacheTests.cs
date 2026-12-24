using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.Data.Sqlite;
using NotchMuse.Core;
using NotchMuse.Sources;
using Xunit;

namespace NotchMuse.Tests;

public sealed class NetEaseLocalCacheTests : IDisposable
{
    private const string SongId = "1234567890123456789";
    private const string QueueJson = """
        [{"track":{"id":1234567890123456789,"name":"星 光（Ｌｉｖｅ）","artists":[{"name":"周杰倫"},{"name":"陳奕迅"}],
                   "album":{"name":"Queue Album"},"duration":203250}}]
        """;
    private const string HistoryJson = """
        {"history":[{"id":"42","name":"星光 (Live)","ar":[{"name":"陈奕迅"},{"name":"周杰伦"}],
                     "al":{"name":"History Album"},"dt":"200000"}]}
        """;
    private static readonly Track VipTrack = new("星光 (Live)", "陈奕迅／周杰伦", "", 0, Platform: "netease");
    private readonly string directory = Directory.CreateTempSubdirectory("notchmuse-netease-").FullName;
    private string QueuePath => Path.Combine(directory, "queue");
    private string HistoryPath => Path.Combine(directory, "history");
    private string WebDbPath => Path.Combine(directory, "webdb.dat");
    private NetEaseLocalQueueIndex Index() => new(QueuePath, HistoryPath);

    [Fact]
    public void RecentCacheSongIdsReturnsNewestUniqueIdsFromIdxAndUcFiles()
    {
        var index = new NetEaseLocalQueueIndex(QueuePath, HistoryPath, directory);
        Assert.Empty(index.RecentCacheSongIds());
        Assert.Null(index.CacheModificationTime);

        var timestamp = new DateTime(2026, 12, 24, 8, 0, 0, DateTimeKind.Utc);
        WriteCacheFile("2633757005-320-ced8.idx", timestamp.AddSeconds(1));
        WriteCacheFile("186016-320-fd32.uc", timestamp.AddSeconds(2));
        WriteCacheFile("2633757005-128-abcd.UC", timestamp.AddSeconds(3));
        WriteCacheFile("12345-320-abcd.uc!", timestamp);
        WriteCacheFile("unrelated.idx", timestamp.AddSeconds(6));
        WriteCacheFile("098765-320-abcd.info", timestamp.AddSeconds(5));
        WriteCacheFile("123456-320-abcd.tmp", timestamp.AddSeconds(4));

        Assert.Equal(new[] { "2633757005", "186016", "12345" }, index.RecentCacheSongIds());
        Assert.Equal(new[] { "2633757005", "186016" }, index.RecentCacheSongIds(2));
        Assert.Empty(index.RecentCacheSongIds(0));
        Assert.Equal(timestamp.AddSeconds(3), index.CacheModificationTime);
    }

    [Fact]
    public async Task WebDbEnrichResolvesTrackIdDurationAndAlbumReadOnly()
    {
        WriteWebDb(
            (40123, """{"track":{"id":"40123","name":"失约海","ar":[{"name":"sea蕊"}],"al":{"name":"失约海"},"dt":207925}}"""),
            (186016, """{"id":186016,"name":"晴天","artists":[{"name":"周杰伦"}],"album":{"name":"叶惠美"},"duration":269000}"""));
        var timestamp = new DateTime(2026, 12, 24, 8, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(WebDbPath, timestamp);
        var originalBytes = File.ReadAllBytes(WebDbPath);
        WriteCacheFile("186016-320-abcd.idx", timestamp.AddSeconds(-2));
        var index = new NetEaseLocalQueueIndex(QueuePath, HistoryPath, directory, WebDbPath);
        Assert.Equal(timestamp, index.CacheModificationTime);
        WriteCacheFile("186016-320-abcd.idx", timestamp.AddSeconds(2));
        Assert.Equal(timestamp.AddSeconds(2), index.CacheModificationTime);

        var track = new Track("失约海", "sea蕊", "", 0, Platform: "netease");
        Assert.Equal(track with { NativeId = "40123", Duration = 207.925, Album = "失约海" }, index.EnrichFromWebDb(track));
        var sunny = track with { Title = "晴天", Artist = "周杰伦" };
        Assert.Equal(sunny with { NativeId = "186016", Duration = 269, Album = "叶惠美" }, index.EnrichFromWebDb(sunny));

        var requests = new List<Uri>();
        using var client = new HttpClient(new Handler(request =>
        {
            requests.Add(request.RequestUri!);
            return """{"code":200,"lrc":{"lyric":"[00:10.00]Offline fixture line"}}""";
        }));
        var source = new NetEaseSource(client, index);
        var result = await source.FetchAsync(track, CancellationToken.None);

        var candidate = Assert.IsType<LyricsCandidate>(result);
        Assert.Equal("40123", candidate.Id);
        Assert.Equal(207.925, candidate.Duration);
        Assert.Equal("失约海", candidate.Album);
        Assert.True(candidate.LiveIdentityVerified);
        var uri = Assert.Single(requests);
        Assert.Equal("/api/song/lyric/v1", uri.AbsolutePath);
        Assert.StartsWith("?id=40123&", uri.Query);
        requests.Clear();
        var engineResult = await new LyricsEngine([source]).FindAsync(track, CancellationToken.None);
        Assert.Equal("40123", engineResult.Decision.Winner?.Id);
        Assert.Equal(207.925, engineResult.Decision.EstimatedDuration);
        Assert.Equal(uri, Assert.Single(requests));
        Assert.Equal(originalBytes, File.ReadAllBytes(WebDbPath));
        Assert.Equal(timestamp, File.GetLastWriteTimeUtc(WebDbPath));
    }

    [Fact]
    public void WebDbEnrichRejectsAmbiguousDifferentDurationVersions()
    {
        WriteWebDb(
            (40123, """{"id":40123,"name":"失约海","ar":[{"name":"sea蕊"}],"dt":207925}"""),
            (40124, """{"id":40124,"name":"失约海","ar":[{"name":"sea蕊"}],"dt":173000}"""));
        var index = new NetEaseLocalQueueIndex(QueuePath, HistoryPath, webDbPath: WebDbPath);
        var track = new Track("失约海", "sea蕊", "", 0, Platform: "netease");

        Assert.Equal(track, index.EnrichFromWebDb(track));
    }

    [Fact]
    public async Task NetEaseSourceResolvesSongIdAndDurationFromAudioCacheSkippingPrecachedNextTrack()
    {
        var timestamp = new DateTime(2026, 12, 24, 8, 0, 0, DateTimeKind.Utc);
        WriteCacheFile("2633757005-320-ced8befae4fadf54ebcf336569f9cfb7.idx", timestamp);
        WriteCacheFile("186016-320-abcd.idx", timestamp.AddSeconds(1));

        var paths = new List<string>();
        using var client = new HttpClient(new Handler(request =>
        {
            var uri = request.RequestUri!;
            paths.Add(uri.AbsolutePath);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal(new Uri("https://music.163.com/"), request.Headers.Referrer);
            switch (uri.AbsolutePath)
            {
                case "/api/song/detail/":
                    Assert.Equal("?ids=[186016,2633757005]", Uri.UnescapeDataString(uri.Query));
                    return """
                        {"code":200,"songs":[
                            {"id":186016,"name":"晴天","artists":[{"name":"周杰伦"}],"album":{"name":"叶惠美"},"duration":269000},
                            {"id":2633757005,"name":"皇家蓝(ft. Rapeter)","ar":[{"name":"程思源"},{"name":"Rapeter"}],"al":{"name":"皇家蓝"},"dt":218571}
                        ]}
                        """;
                case "/api/song/lyric/v1":
                    Assert.StartsWith("?id=2633757005&", uri.Query);
                    return """{"code":200,"lrc":{"lyric":"[00:10.00]Offline fixture line"}}""";
                default:
                    throw new InvalidOperationException($"Unexpected request: {uri}");
            }
        }));
        var track = new Track("皇家蓝(ft. Rapeter)", "程思源", "", 0, Platform: "netease");
        var index = new NetEaseLocalQueueIndex(QueuePath, HistoryPath, directory);

        var result = await new NetEaseSource(client, index).FetchAsync(track, CancellationToken.None);

        var candidate = Assert.IsType<LyricsCandidate>(result);
        Assert.Equal("2633757005", candidate.Id);
        Assert.Equal("皇家蓝", candidate.Album);
        Assert.Equal("程思源, Rapeter", candidate.Artist);
        Assert.Equal(218.571, candidate.Duration);
        Assert.True(candidate.LiveIdentityVerified);
        Assert.Equal("Offline fixture line", Assert.Single(candidate.Document.Lines).Text);
        Assert.Equal(new[] { "/api/song/detail/", "/api/song/lyric/v1" }, paths);
    }

    private void WriteCacheFile(string name, DateTime timestamp)
    {
        var path = Path.Combine(directory, name);
        File.WriteAllBytes(path, []);
        File.SetLastWriteTimeUtc(path, timestamp);
    }

    private void WriteWebDb(params (long Id, string Json)[] tracks)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = WebDbPath,
            Pooling = false
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE web_track (tid INTEGER PRIMARY KEY, track TEXT)";
        command.ExecuteNonQuery();
        command.CommandText = "INSERT INTO web_track (tid, track) VALUES (@id, @track)";
        var id = command.Parameters.Add("@id", SqliteType.Integer);
        var track = command.Parameters.Add("@track", SqliteType.Text);
        foreach (var row in tracks)
        {
            id.Value = row.Id;
            track.Value = row.Json;
            command.ExecuteNonQuery();
        }
    }

    [Fact]
    public void QueueHasPriorityAndOnlyFillsMissingFields()
    {
        File.WriteAllText(QueuePath, QueueJson, new UTF8Encoding(true));
        File.WriteAllText(HistoryPath, HistoryJson);
        var index = Index();
        var enriched = index.Enrich(VipTrack);
        Assert.Equal(203.25, enriched.Duration);
        Assert.Equal("Queue Album", enriched.Album);
        Assert.Equal(SongId, enriched.NativeId);

        var atTolerance = VipTrack with { Duration = 208.25 };
        Assert.Equal(atTolerance with { NativeId = SongId, Album = "Queue Album" }, index.Enrich(atTolerance));
        var outsideTolerance = atTolerance with { Duration = 208.26 };
        Assert.Equal(outsideTolerance, index.Enrich(outsideTolerance));
        var withExistingMetadata = VipTrack with { Album = "History Album", NativeId = "42", Duration = 202 };
        Assert.Equal(withExistingMetadata, index.Enrich(withExistingMetadata));
        Assert.Equal(VipTrack with { Platform = "qq" }, index.Enrich(VipTrack with { Platform = "qq" }));
    }

    [Fact]
    public void MissingCorruptAndOversizeFilesFallBackAndTimestampsInvalidateBothCaches()
    {
        var index = Index();
        Assert.Equal(VipTrack, index.Enrich(VipTrack));
        File.WriteAllText(QueuePath, "{broken");
        File.WriteAllText(HistoryPath, HistoryJson);
        var firstStamps = index.ModificationTimes;
        Assert.Equal(VipTrack with { Duration = 200, Album = "History Album", NativeId = "42" }, index.Enrich(VipTrack));

        File.WriteAllText(HistoryPath, HistoryJson.Replace("200000", "201000", StringComparison.Ordinal));
        File.SetLastWriteTimeUtc(HistoryPath, firstStamps.History!.Value);
        Assert.Equal(200, index.Enrich(VipTrack).Duration);
        File.SetLastWriteTimeUtc(HistoryPath, firstStamps.History!.Value.AddSeconds(2));
        Assert.Equal(201, index.Enrich(VipTrack).Duration);

        File.WriteAllText(QueuePath, "{\"queue\":" + QueueJson + "}");
        File.SetLastWriteTimeUtc(QueuePath, firstStamps.Queue!.Value.AddSeconds(2));
        Assert.Equal(SongId, index.Enrich(VipTrack).NativeId);

        using (var file = File.OpenWrite(QueuePath)) file.SetLength(32 * 1024 * 1024 + 1);
        File.SetLastWriteTimeUtc(QueuePath, firstStamps.Queue!.Value.AddSeconds(4));
        Assert.Equal("42", index.Enrich(VipTrack).NativeId);
        File.Delete(HistoryPath);
        Assert.Equal(VipTrack, index.Enrich(VipTrack));
    }

    [Fact]
    public async Task ExactIdWithNoDurationUsesVerifiedCatalogMetadataWithoutRefetchingLyrics()
    {
        var paths = new List<string>();
        using var client = new HttpClient(new Handler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            paths.Add(path);
            return path == "/api/search/get" ? """
                {"code":200,"result":{"songs":[
                    {"id":7,"name":"Song","ar":[{"name":"Artist"}],"dt":200000},
                    {"id":42,"name":"Song","ar":[{"name":"Artist"}],"dt":200000}
                ]}}
                """ : """{"code":200,"lrc":{"lyric":"[00:10.00]Vocal line"}}""";
        }));
        var track = new Track("Song", "Artist", "", 0, Platform: "netease", NativeId: "42");
        var result = await new NetEaseSource(client).FetchAsync(track, CancellationToken.None);
        var exact = Assert.IsType<LyricsCandidate>(result);
        Assert.Equal("42", exact.Id);
        Assert.Equal(200, exact.Duration);
        Assert.True(exact.LiveIdentityVerified);
        Assert.Equal(new[] { "/api/song/lyric/v1", "/api/search/get" }, paths);
    }

    [Fact]
    public void AmbiguousRecordingsAndConflictingArtistsOrVersionsStayUnenriched()
    {
        File.WriteAllText(QueuePath, QueueJson[..^1] + "," +
            QueueJson[1..].Replace(SongId, "99", StringComparison.Ordinal)
                .Replace("203250", "205500", StringComparison.Ordinal));
        File.WriteAllText(HistoryPath, HistoryJson);
        var index = Index();
        Assert.Equal(VipTrack, index.Enrich(VipTrack));
        var wrongArtist = VipTrack with { Artist = "方大同" };
        Assert.Equal(wrongArtist, index.Enrich(wrongArtist));
        var wrongVersion = VipTrack with { Title = "星光" };
        Assert.Equal(wrongVersion, index.Enrich(wrongVersion));
    }

    [Fact]
    public void HistoryDuplicatesAndCollaboratorSubsetStillEnrichMetadata()
    {
        File.WriteAllText(HistoryPath, """
            {"history":[
              {"id":"42","name":"Song","ar":[{"name":"主唱"},{"name":"合作歌手"}],"al":{"name":"Album"},"dt":200000},
              {"id":"42","name":"Song","ar":[{"name":"主唱"},{"name":"合作歌手"}],"al":{"name":"Album"},"dt":200500},
              {"id":"99","name":"Song","ar":[{"name":"主唱"},{"name":"合作歌手"}],"al":{"name":"Album"},"dt":200800}
            ]}
            """);

        var track = new Track("Song", "主唱", "", 0, Platform: "netease");
        var enriched = Index().Enrich(track);

        Assert.Equal(200, enriched.Duration);
        Assert.Equal("42", enriched.NativeId);
        Assert.Equal("Album", enriched.Album);
    }

    [Fact]
    public async Task ManualNetEaseSearchUsesCatalogRequestAndReturnsCandidates()
    {
        var requests = new List<HttpRequestMessage>();
        using var client = new HttpClient(new Handler(request =>
        {
            requests.Add(request);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("application/x-www-form-urlencoded", request.Content!.Headers.ContentType!.ToString());
            Assert.False(request.Headers.Contains("Cookie"));
            Assert.DoesNotContain("Chrome/", request.Headers.UserAgent.ToString(), StringComparison.Ordinal);
            Assert.Contains("s=Song", request.Content.ReadAsStringAsync().GetAwaiter().GetResult(), StringComparison.Ordinal);
            return """
                {"code":200,"result":{"songs":[
                  {"id":7,"name":"Song","ar":[{"name":"Artist"}],"al":{"name":"Album"},"dt":200000},
                  {"id":8,"name":"Song (Live)","ar":[{"name":"Artist"}],"al":{"name":"Album"},"dt":201000}
                ]}}
                """;
        }));

        var engine = new LyricsEngine([new NetEaseSource(client)]);
        var rows = await engine.SearchManualCandidatesAsync("Song", "Artist",
            new Track("Song", "Artist", "Album", 200, Platform: "netease"), CancellationToken.None);

        Assert.True(rows.Count >= 2);
        Assert.NotEmpty(requests);
        Assert.Equal("/api/search/get", requests[0].RequestUri!.AbsolutePath);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task QueueIdFetchesLyricsWithoutSearchingAndPrefersYrc(bool hasYrc)
    {
        File.WriteAllText(QueuePath, QueueJson);
        using var client = new HttpClient(new Handler(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("/api/song/lyric/v1", request.RequestUri!.AbsolutePath);
            Assert.Contains($"id={SongId}&", request.RequestUri.Query);
            Assert.False(request.Headers.Contains("Cookie"));
            return hasYrc
                ? """{"code":200,"yrc":{"lyric":"[9000,1400](9000,700,0)第一(9700,700,0)句歌词"},"lrc":{"lyric":"[00:09.00]Fallback lyrics"}}"""
                : """{"code":200,"lrc":{"lyric":"[00:09.00]Fallback lyrics"}}""";
        }));
        var track = Index().Enrich(VipTrack);
        var source = new NetEaseSource(client);
        var result = await new LyricsEngine([source]).FindAsync(track, CancellationToken.None);
        var candidate = Assert.IsType<LyricsCandidate>(result.Decision.Winner);
        Assert.Equal(SongId, candidate.Id);
        Assert.Equal("netease", candidate.Platform);
        Assert.True(candidate.LiveIdentityVerified);
        Assert.Equal(203.25, candidate.Duration);
        Assert.Equal(hasYrc ? "第一句歌词" : "Fallback lyrics", Assert.Single(candidate.Document.Lines).Text);
    }

    [Theory]
    [InlineData(SongId, true)]
    [InlineData("00123", false)]
    [InlineData("123/45", false)]
    public async Task MissingOrInvalidExactIdFallsBackToNormalSearch(string id, bool tryExact)
    {
        var paths = new List<string>();
        using var client = new HttpClient(new Handler(request =>
        {
            var uri = request.RequestUri!;
            paths.Add(uri.AbsolutePath);
            return uri.AbsolutePath switch
            {
                "/api/search/get" => """
                    {"code":200,"result":{"songs":[{"id":99,"name":"Song","ar":[{"name":"Artist"}],"dt":200000}]}}
                    """,
                "/api/song/lyric/v1" when uri.Query.Contains("id=99&", StringComparison.Ordinal) =>
                    """{"code":200,"lrc":{"lyric":"[00:10.00]Vocal line"}}""",
                _ => """{"code":200}"""
            };
        }));
        var track = new Track("Song", "Artist", "", 200, Platform: "netease", NativeId: id);
        var fallback = await new NetEaseSource(client).FetchAsync(track, CancellationToken.None);
        Assert.Equal("99", fallback?.Id);
        Assert.Equal(tryExact
            ? new[] { "/api/song/lyric/v1", "/api/song/lyric", "/api/search/get", "/api/song/lyric/v1" }
            : new[] { "/api/search/get", "/api/song/lyric/v1" }, paths);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private sealed class Handler(Func<HttpRequestMessage, string> reply) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(reply(request)) });
    }
}
