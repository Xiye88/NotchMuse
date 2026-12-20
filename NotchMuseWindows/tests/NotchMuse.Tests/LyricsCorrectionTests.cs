using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NotchMuse.Core;
using NotchMuse.Sources;
using Xunit;

namespace NotchMuse.Tests;

public sealed class LyricsCorrectionTests
{
    private const string SodaId = "7668140588072962058";
    private static readonly Track Track = new("Song", "Artist", "Album", 200, Platform: "spotify", NativeId: "track123");
    private static readonly Track SodaTrack = new("有过涟漪就够了 (Live)", "周杰伦", "Album", 200, Platform: "soda");

    [Fact]
    public void QueueCacheValidatesEnvelopeAndReloadsEachFileTimestamp()
    {
        using var files = new TemporaryDirectory();
        var path = Path.Combine(files.Root, "QueueCache");
        var entries = Path.Combine(files.Root, "entries.db");
        File.WriteAllBytes(path, [0, 0, 0, 0, 0x1f, 0x8b]);
        var index = new SodaLocalQueueIndex(path, entries);
        Assert.Empty(index.QueueTracks());
        var old = index.ModificationTimes;

        WriteQueue(path);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(2));
        var row = Assert.Single(index.QueueTracks());
        Assert.Equal(new SodaLocalQueueIndex.Recording(SodaId, SodaTrack.Title, SodaTrack.Artist, 200, "Album"), row);
        Assert.NotEqual(old.Queue, index.ModificationTimes.Queue);

        File.WriteAllText(entries, "cache");
        File.SetLastWriteTimeUtc(entries, DateTime.UtcNow.AddMinutes(-1));
        Assert.NotEqual(old.Entries, index.ModificationTimes.Entries);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EntriesPreferNewestMatchingArtistOverNewerWrongArtist(bool str8)
    {
        var track = SodaTrack with { Title = "租购 (Live)" };
        using var files = new TemporaryDirectory();
        var entries = Path.Combine(files.Root, "entries.db");
        using (var output = File.Create(entries))
        {
            WriteEntry(output, "7668140588072962050", "租 購 （Live）", "周杰倫", str8);
            WriteEntry(output, SodaId, "租 購 （Live）", "周杰倫", str8);
            WriteEntry(output, "7668140588072962059", "租購 （Live）", "陈奕迅", str8);
        }
        var index = new SodaLocalQueueIndex(Path.Combine(files.Root, "QueueCache"), entries);
        Assert.Equal(SodaId, index.MatchEntry(track)?.Id);
        Assert.Null(index.MatchEntry(track with { Artist = "陌生歌手" }));
        Assert.Null(index.MatchEntry(track with { Title = "租购" }));

        using (var output = File.Create(entries))
            WriteEntry(output, "7668140588072962060", "租購 （Live）", null, str8);
        File.SetLastWriteTimeUtc(entries, DateTime.UtcNow.AddMinutes(1));
        Assert.True(Assert.IsType<SodaLocalQueueIndex.Recording>(index.MatchEntry(track)).RequiresArtistConfirmation);
    }

    [Theory]
    [InlineData("krc", 0, true)]
    [InlineData("lrc", 0, true)]
    [InlineData("krc", 1000091, false)]
    public async Task H5IsIndependentOfPcCircuit(string type, int status, bool expected)
    {
        using var files = new TemporaryDirectory();
        var queue = Path.Combine(files.Root, "QueueCache");
        WriteQueue(queue);
        var circuit = new SodaSource.EmptyResponseCircuit();
        for (var i = 0; i < 3; i++) circuit.Observe(200, 0, Environment.TickCount64);
        var calls = 0;
        using var client = new HttpClient(new Handler(request =>
        {
            calls++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("beta-luna.douyin.com", request.RequestUri!.Host);
            Assert.Contains($"track_id={SodaId}&device_platform=web", request.RequestUri.Query);
            Assert.Contains("Mozilla", request.Headers.UserAgent.ToString());
            var content = type == "krc" ? "[1000,2000]<0,1000,0>Hello <1000,1000,0>world" : "[00:01.00]Hello world";
            return Json(JsonSerializer.Serialize(new { status_code = status, lyric = new { type, content } }));
        }));
        var candidate = await new SodaSource(client, new(queue), circuit).FetchAsync(SodaTrack, CancellationToken.None);
        Assert.Equal(1, calls);
        if (!expected)
        {
            Assert.Null(candidate);
            return;
        }
        Assert.NotNull(candidate);
        Assert.Equal("Soda", candidate.Provider);
        Assert.Equal("soda", candidate.Platform);
        Assert.Equal(SodaId, candidate.Id);
        var line = Assert.Single(candidate.Document.Lines);
        Assert.Equal("Hello world", line.Text);
        Assert.Equal(type == "krc" ? 2 : 0, line.Words?.Count ?? 0);
    }

    [Fact]
    public async Task EntriesWithoutAnArtistRequireH5IdentityConfirmation()
    {
        using var files = new TemporaryDirectory();
        var path = Path.Combine(files.Root, "entries.db");
        using (var output = File.Create(path))
            WriteEntry(output, SodaId, SodaTrack.Title, null, true);
        var circuit = new SodaSource.EmptyResponseCircuit();
        for (var i = 0; i < 3; i++) circuit.Observe(200, 0, Environment.TickCount64);

        var artist = "";
        using var client = new HttpClient(new Handler(_ => Json(JsonSerializer.Serialize(new
        {
            status_code = 0,
            track = new { id = SodaId, name = SodaTrack.Title, artists = artist, duration = 200000 },
            lyric = new { type = "lrc", content = "[00:01.00]Official line" }
        }))));
        var source = new SodaSource(client, new(Path.Combine(files.Root, "QueueCache"), path), circuit);
        Assert.Null(await source.FetchAsync(SodaTrack, CancellationToken.None));
        artist = "陈奕迅";
        Assert.Null(await source.FetchAsync(SodaTrack, CancellationToken.None));
        artist = "周杰倫";
        Assert.NotNull(await source.FetchAsync(SodaTrack, CancellationToken.None));
    }

    [Fact]
    public void ManualStorePersistsAndRejectsCrossTrackWrites()
    {
        using var files = new TemporaryDirectory();
        var stable = new ManualLyricsStore(files.Root);
        var test = new ManualLyricsStore(files.Root, isTestBuild: true);
        var key = ManualLyricsStore.RecordingKey(Track);
        var otherKey = ManualLyricsStore.RecordingKey(Track with { NativeId = "another-track" });
        var imported = Candidate("Local LRC") with { Id = null, Document = LyricParser.Parse("[offset:500]\n[00:10]first line") };
        Assert.False(stable.TrySave(key, otherKey, new(imported, .5)));
        Assert.Null(stable.Get(key));
        Assert.True(stable.TrySave(key, key, new(imported, .5)));
        Assert.True(test.TrySave(key, key, new(null, -.5)));

        var saved = new ManualLyricsStore(files.Root).Get(key);
        Assert.NotNull(saved);
        Assert.Equal(0.5, saved.OffsetSeconds);
        Assert.Equal(imported.Document.Lines[0].Text, saved.Candidate?.Document.Lines[0].Text);
        Assert.Null(new ManualLyricsStore(files.Root).Get(otherKey));
        var testSaved = new ManualLyricsStore(files.Root, isTestBuild: true).Get(key);
        Assert.NotNull(testSaved);
        Assert.Equal(-.5, testSaved.OffsetSeconds);
        Assert.Null(testSaved.Candidate);

        var lines = saved.Candidate!.Document.Normalized;
        Assert.NotNull(LyricTimelineEvaluator.Evaluate(lines, ManualLyricsStore.PlaybackPosition(8.8, .2, .5)));
        Assert.Null(LyricTimelineEvaluator.Evaluate(lines, ManualLyricsStore.PlaybackPosition(9.7, .2, -.5)));
        Assert.True(stable.TrySave(key, key, null));
        Assert.Null(new ManualLyricsStore(files.Root).Get(key));
    }

    [Fact]
    public async Task OptInPostsAnExplicitWhitelistWithFixedContentLength()
    {
        var postCount = 0;
        using var client = new HttpClient(new Handler(request =>
        {
            postCount++;
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/api/v1/lyrics-corrections", request.RequestUri!.AbsolutePath);
            Assert.Matches("^[a-f0-9]{64}$", Assert.Single(request.Headers.GetValues("X-Device-Hash")));
            var content = request.Content!;
            Assert.True(content.Headers.ContentLength is > 0 and <= 8192);
            using var body = JsonDocument.Parse(content.ReadAsStream());
            Assert.Equal(new[] { "album", "app_version", "artist", "auto_failure_reason", "auto_sources", "chosen_provider",
                "chosen_provider_id", "client_ts", "document_hash", "duration_seconds", "native_track_id", "platform",
                "recording_key", "rules_version", "title" },
                body.RootElement.EnumerateObject().Select(x => x.Name).Order(StringComparer.Ordinal));
            return new HttpResponseMessage(HttpStatusCode.Accepted);
        }));
        var sync = new LyricsCorrectionSync(client, "0.9.2-test");
        await sync.ShareAsync(false, Track, Candidate("NetEase", "12345"), "file:secret", "/personal/path", []);
        Assert.Equal(0, postCount);
        await sync.ShareAsync(true, Track, Candidate("Local LRC"), "file:secret", "/personal/path", []);
        Assert.Equal(0, postCount);
        await sync.ShareAsync(true, Track, Candidate("NetEase", "12345"), "file:secret", "/personal/path", []);
        Assert.Equal(1, postCount);
    }

    [Theory]
    [InlineData("Soda", SodaId)]
    [InlineData("AMLL", "a1b2-c3.ttml")]
    public async Task UnknownPlayerDurationUsesCandidateDurationAndBuildsMatchingWireKey(string provider, string id)
    {
        var track = Track with { Duration = 0, NativeId = null };
        var candidate = Candidate(provider, id) with { Duration = 201.25 };
        var count = 0;
        using var client = new HttpClient(new Handler(request =>
        {
            count++;
            using var body = JsonDocument.Parse(request.Content!.ReadAsStream());
            var fields = body.RootElement;
            Assert.Equal("spotify|metadata|song|artist|201|album", fields.GetProperty("recording_key").GetString());
            Assert.Equal(201.25, fields.GetProperty("duration_seconds").GetDouble());
            Assert.Equal(provider, fields.GetProperty("chosen_provider").GetString());
            Assert.Equal(id, fields.GetProperty("chosen_provider_id").GetString());
            Assert.Equal(new[] { "AMLL", "Soda" }, fields.GetProperty("auto_sources").EnumerateArray().Select(item => item.GetString()));
            Assert.Equal("wrong_match", fields.GetProperty("auto_failure_reason").GetString());
            Assert.False(fields.TryGetProperty("search_artist", out _));
            Assert.False(fields.TryGetProperty("search_title", out _));
            Assert.DoesNotContain("Lyric excerpt", fields.GetRawText());
            return new HttpResponseMessage(HttpStatusCode.Accepted);
        }));
        var sync = new LyricsCorrectionSync(client, "0.9.2-test");
        Assert.True(LyricsCorrectionSync.CanShare(track, candidate));
        Assert.False(LyricsCorrectionSync.CanShare(track, candidate with { Duration = 0 }));
        Assert.False(LyricsCorrectionSync.CanShare(track, candidate with { Duration = double.NaN }));
        Assert.False(LyricsCorrectionSync.CanShare(track, candidate with { Id = "../private.ttml" }));
        await sync.ShareAsync(false, track, candidate, "/private/song.lrc", "user@example.com", []);
        Assert.Equal(0, count);
        await sync.ShareAsync(true, track, candidate, "/private/song.lrc", "user@example.com",
            [new("Soda", null, "empty"), new("AMLL", null, "empty")]);
        Assert.Equal(1, count);
    }

    [Theory]
    [InlineData("revoked")]
    [InlineData("expired")]
    [InlineData("tampered")]
    [InlineData("version")]
    [InlineData("duration")]
    [InlineData("rollback")]
    public async Task ManualThenPublicThenStrictAuto(string fallback)
    {
        using var files = new TemporaryDirectory();
        var clock = new TestClock();
        var key = ManualLyricsStore.RecordingKey(Track);
        var catalog = Catalog(clock.Now, key);
        var publicRequests = 0;
        var providerRequests = 0;
        using var client = new HttpClient(new Handler(request =>
        {
            if (request.RequestUri!.Host == "notchmuse.com")
            {
                publicRequests++;
                return Json(catalog);
            }
            providerRequests++;
            return Json("{\"code\":200,\"lrc\":{\"lyric\":\"[00:10.00]Public lyrics\"}}");
        }));
        var mappings = new PublicLyricsMappingStore(client, files.Root, timeProvider: clock);
        var store = new ManualLyricsStore(files.Root);
        var automatic = Candidate("Exact Auto", Track.NativeId!);
        var engine = new LyricsEngine([new NetEaseSource(client), new FixedSource(automatic)], store, mappings);
        Assert.True(store.TrySave(key, key, new(Candidate("Local LRC"), 0)));
        Assert.Equal("manual_override", (await engine.FindAsync(Track, CancellationToken.None)).Decision.Reason);
        Assert.Equal(0, publicRequests);
        Assert.Equal(0, providerRequests);

        // Use a separate provider client so automatic fallback stays deterministic and offline.
        using var provider = new HttpClient(new Handler(request =>
        {
            if (request.RequestUri!.AbsolutePath.Contains("/search/", StringComparison.Ordinal)) return Json("{\"result\":{\"songs\":[]}}");
            return Json("{\"code\":200,\"lrc\":{\"lyric\":\"[00:10.00]Public lyrics\"}}");
        }));
        engine = new LyricsEngine([new NetEaseSource(provider), new FixedSource(automatic)], store, mappings);
        Assert.True(store.TrySave(key, key, null));
        var shared = await engine.FindAsync(Track, CancellationToken.None);
        Assert.Equal("public_mapping", shared.Decision.Reason);
        Assert.Equal("NetEase", shared.Decision.Winner?.Provider);
        var restarted = new PublicLyricsMappingStore(client, files.Root, timeProvider: clock);
        Assert.NotNull(restarted.Lookup(Track));

        var replay = Track;
        switch (fallback)
        {
            case "revoked": catalog = Catalog(clock.Now, key, revoked: true); break;
            case "expired": clock.Now = clock.Now.AddHours(25); break;
            case "tampered": catalog = catalog.Replace("12345", "12346", StringComparison.Ordinal); break;
            case "version": replay = Track with { Title = "Song (Live)" }; break;
            case "duration": replay = Track with { Duration = 210 }; break;
            case "rollback": catalog = Catalog(clock.Now, key, version: 0); break;
        }
        await mappings.RefreshAsync(CancellationToken.None, force: true);
        Assert.Null(mappings.Lookup(replay));
        var result = await engine.FindAsync(replay, CancellationToken.None, force: true);
        Assert.NotEqual("public_mapping", result.Decision.Reason);
        if (fallback is not ("version" or "duration"))
            Assert.Equal("Exact Auto", result.Decision.Winner?.Provider);
    }

    private static LyricsCandidate Candidate(string provider, string id = "id") => new(provider, Track.Platform, id,
        Track.Title, Track.Artist, Track.Album, Track.Duration,
        new(Enumerable.Range(0, 15).Select(i => new LyricLine(10 * i, $"Lyric excerpt number {i}")).ToArray()), 100);

    private static string Catalog(DateTimeOffset now, string key, bool revoked = false, int version = 1)
    {
        var second = now.ToUnixTimeSeconds();
        // Key order matches the server's independent canonical JSON encoding.
        var mapping = new SortedDictionary<string, object?>(StringComparer.Ordinal)
        {
            ["duration_tolerance"] = 5, ["expected_duration"] = 200, ["native_track_id"] = Track.NativeId,
            ["platform"] = Track.Platform, ["provider"] = "NetEase", ["provider_id"] = "12345",
            ["recording_key"] = key, ["rules_version"] = "1", ["verified_at"] = second - 1, ["version_tags"] = Array.Empty<string>()
        };
        var body = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["catalog_version"] = version, ["expires_at"] = second + 86400, ["generated_at"] = second,
            ["mappings"] = revoked ? Array.Empty<SortedDictionary<string, object?>>() : new[] { mapping },
            ["revoked_keys"] = revoked ? new[] { key } : Array.Empty<string>(), ["schema_version"] = 1
        };
        var canonical = JsonSerializer.SerializeToUtf8Bytes(body);
        body["sha256"] = Convert.ToHexString(SHA256.HashData(canonical)).ToLowerInvariant();
        return JsonSerializer.Serialize(body);
    }

    private static void WriteQueue(string path)
    {
        using var file = File.Create(path);
        file.Write("LUNA"u8);
        using var gzip = new GZipStream(file, CompressionMode.Compress);
        JsonSerializer.Serialize(gzip, new
        {
            queue = new[] { new { id = SodaId, name = SodaTrack.Title, artists = new { name = new[] { SodaTrack.Artist } },
                duration = 200000, album = new { name = "Album" } } }
        });
    }

    private static void WriteEntry(Stream stream, string id, string title, string? artist, bool str8)
    {
        stream.Write(Encoding.ASCII.GetBytes(id));
        var bytes = Encoding.UTF8.GetBytes(title);
        if (str8 || bytes.Length > 31)
        {
            stream.WriteByte(0xd9);
            stream.WriteByte((byte)bytes.Length);
        }
        else stream.WriteByte((byte)(0xa0 + bytes.Length));
        stream.Write(bytes);
        stream.WriteByte(0xa5);
        stream.Write("track"u8);
        if (artist is not null)
        {
            stream.Write("7668140588072962111"u8);
            stream.Write(Encoding.UTF8.GetBytes(artist));
        }
        stream.WriteByte(0);
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> handle) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(handle(request));
    }

    private sealed class FixedSource(LyricsCandidate candidate) : ILyricsSource
    {
        public string Name => candidate.Provider;
        public Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken) =>
            Task.FromResult<LyricsCandidate?>(candidate);
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.FromUnixTimeSeconds(1797730000);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("notchmuse-").FullName;
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
