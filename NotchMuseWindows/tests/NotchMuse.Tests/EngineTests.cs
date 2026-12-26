using System.Diagnostics;
using System.IO.Compression;
using System.IO;
using System.Net.Http;
using System.Text;
using NotchMuse.Core;
using NotchMuse.Sources;
using Xunit;

namespace NotchMuse.Tests;

public sealed class EngineTests
{
    private static readonly Track Song = new("Song", "Artist", "", 200);
    private static LyricsCandidate Candidate(string provider = "QQ", int count = 15, double shift = 0, string? album = null) =>
        new(provider, provider.ToLowerInvariant(), "id", "Song", "Artist", album, 200,
            new(Enumerable.Range(0, count).Select(i => new LyricLine(i * 10 + shift, $"Vocal phrase number {i}")).ToArray()), 100);

    [Theory]
    [InlineData(215, true)]
    [InlineData(200, false)]
    public void TrackSwitchClearsLyricsAndLooksUpBeforeDurationArrives(double previousDuration, bool previousLookupHit)
    {
        var gate = new TrackLookupGate();
        var first = new Track("A", "Artist", "", previousDuration);
        var firstIdentity = new TrackIdentity(first.Title, first.Artist, "Spotify.exe");
        Assert.Equal((true, true), gate.Evaluate(firstIdentity, first));
        gate.Start(first);
        var displayedLyrics = previousLookupHit ? Candidate() : null;

        var second = first with { Title = "B", Duration = 0 };
        var secondIdentity = firstIdentity with { Title = second.Title };
        var trackSwitch = gate.Evaluate(secondIdentity, second);
        Assert.Equal((true, true), trackSwitch);
        if (trackSwitch.TrackChanged) displayedLyrics = null;
        Assert.Null(displayedLyrics);
        gate.Start(second);
        second = second with { Duration = 215 };
        Assert.Equal((false, true), gate.Evaluate(secondIdentity, second));
        gate.Start(second);

        Assert.Equal((false, false), gate.Evaluate(secondIdentity, second));
        Assert.Equal((false, false), gate.Evaluate(secondIdentity, second with { Duration = 216 }));
        Assert.Equal((false, true), gate.Evaluate(secondIdentity, second with { Duration = 216.01 }));
    }

    [Fact]
    public void CanceledLookupCanRetryAtTheSameDuration()
    {
        var gate = new TrackLookupGate();
        var track = new Track("A", "Artist", "", 200);
        var identity = new TrackIdentity(track.Title, track.Artist, "Spotify.exe");
        gate.Evaluate(identity, track);
        var lookup = gate.Start(track);
        Assert.False(gate.Evaluate(identity, track).ShouldLookup);

        gate.Cancel(lookup);
        Assert.False(gate.TryComplete(lookup, null));
        Assert.True(gate.Evaluate(identity, track).ShouldLookup);
    }

    [Theory]
    [InlineData("Kenshi Yonezu", "米津玄师")]
    [InlineData("Hikaru Utada", "宇多田ヒカル")]
    [InlineData("Official HIGE DANdism", "Official髭男dism")]
    [InlineData("Fujii Kaze", "藤井風")]
    [InlineData("Yorushika", "ヨルシカ")]
    [InlineData("Aimyon", "あいみょん")]
    [InlineData("Sakanaction", "サカナクション")]
    [InlineData("Sukima Switch", "スキマスイッチ")]
    [InlineData("Jay Chou", "周杰倫")]
    public void ArtistAliasesNormalize(string a, string b) => Assert.Equal(TrackMatcher.ArtistKey(a), TrackMatcher.ArtistKey(b));

    [Theory]
    [InlineData(5, false, true)] [InlineData(8, false, true)] [InlineData(8.01, false, false)]
    [InlineData(22, true, true)] [InlineData(22.01, true, false)] [InlineData(41, true, false)]
    public void DurationGates(double difference, bool video, bool accepted) =>
        Assert.Equal(accepted, TrackMatcher.Score(Song with { IsMusicVideo = video }, "Song", "Artist", 200 + difference) > 0);

    [Fact] public void EnhancedLrcRetainsWordTimingsAndOffset()
    {
        var doc = LyricParser.Parse("[offset:500]\n[00:10.000]<00:10.000>Hello <00:11.000>world<00:12.000>");
        Assert.Equal(9.5, doc.Normalized[0].Start); Assert.Equal(2, doc.Normalized[0].Words!.Count);
        Assert.Equal(11.5, doc.Normalized[0].End); Assert.Equal("Hello world", doc.Lines[0].Text);
    }
    [Fact] public void RepeatedLrcTimestampsExpand() => Assert.Equal(new[] { 10d, 20d }, LyricParser.Parse("[00:10][00:20]Hello").Lines.Select(l => l.Start));
    [Fact] public void MalformedLrcIsIgnored() => Assert.Empty(LyricParser.Parse("[bad]Hello\nhello").Lines);
    [Fact] public void YrcAbsoluteWordsAndKrcRelativeWordsAgree()
    {
        var y = LyricParser.ParseRich("[10000,2000](10000,1000,0)Hello(11000,1000,0)world", false);
        var k = LyricParser.ParseRich("[10000,2000]<0,1000,0>Hello<1000,1000,0>world", true);
        Assert.Equal(y.Lines[0].Words, k.Lines[0].Words);
    }
    [Fact] public void KrcDecryptsOfficialEnvelope()
    {
        const string raw = "[1000,2000]<0,2000,0>hello";
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionMode.Compress, true)) zlib.Write(Encoding.UTF8.GetBytes(raw));
        byte[] key = [0x40, 0x47, 0x61, 0x77, 0x5e, 0x32, 0x74, 0x47, 0x51, 0x36, 0x31, 0x2d, 0xce, 0xd2, 0x6e, 0x69];
        var bytes = output.ToArray(); for (var i = 0; i < bytes.Length; i++) bytes[i] ^= key[i % key.Length];
        Assert.Equal(raw, KugouSource.DecodeKrc(Convert.ToBase64String(Encoding.ASCII.GetBytes("krc1").Concat(bytes).ToArray())));
    }
    [Fact] public void FeatIsPreservedInArtist()
    {
        var t = MediaMetadataSanitizer.Clean(new("Artist - Song (feat. Guest) (Official Video) - YouTube Music", "", "", 200), true);
        Assert.Equal("Song", t.Title); Assert.Equal("Artist, Guest", t.Artist); Assert.True(t.IsMusicVideo);
    }
    [Fact] public void NaturalAndArtistIsNotSplit() => Assert.Equal(100, TrackMatcher.Score(Song with { Artist = "Of Monsters and Men" }, "Song", "Of Monsters and Men", 200));
    [Fact] public void MainArtistSubsetScores27() => Assert.Equal(97, TrackMatcher.Score(Song, "Song", "Artist, Guest", 200));
    [Fact] public void UnrelatedArtistCannotScore() => Assert.Equal(0, TrackMatcher.Score(Song, "Song", "Other", 200));
    [Fact] public void MissingAlbumSkipsAlbumVersionGate() => Assert.Null(TrackMatcher.IdentityRejection(Song, "Song", "Artist", "Live"));
    [Fact] public void LiveRecordingIsRejected() => Assert.Equal("version_mismatch", TrackMatcher.IdentityRejection(Song, "Song (Live)", "Artist", ""));
    [Fact] public void StrictSoloFallbackAcceptsFullVocals() => Assert.NotNull(LyricsSelection.Select([Candidate()], Song with { Album = "Unmatched Release" }).Winner);
    [Theory] [InlineData(5, 100)] [InlineData(11, 100)] [InlineData(15, 95)]
    public void StrictSoloRejectsWeakEvidence(int count, int score) => Assert.Null(LyricsSelection.Select([Candidate(count: count) with { MatcherScore = score }], Song with { Album = "Unmatched Release" }).Winner);
    [Fact] public void SoloRejectsShortCoverage() => Assert.Null(LyricsSelection.Select([Candidate() with { Document = new(Enumerable.Range(0, 15).Select(i => new LyricLine(i * 2, "vocal number " + i)).ToArray()) }], Song with { Album = "Unmatched Release" }).Winner);
    [Fact] public void IndependentTimingConflictRejectsBoth() => Assert.Null(LyricsSelection.Select([Candidate(), Candidate("NetEase", shift: 5)], Song).Winner);
    [Fact]
    public void IndependentLyricsWithNoCommonBodyRejectBoth()
    {
        var qq = Candidate();
        var netease = Candidate("NetEase");
        netease = netease with
        {
            Document = new(netease.Document.Lines.Select((line, i) => line with { Text = $"Completely different words {i}" }).ToArray())
        };

        var decision = LyricsSelection.Select([qq, netease], Song);
        Assert.Null(decision.Winner);
        Assert.Equal("content_ambiguity", decision.Reason);
        Assert.Equal("unresolved_content_ambiguity", decision.Rejected["QQ"]);
        Assert.Equal("unresolved_content_ambiguity", decision.Rejected["NetEase"]);
    }
    [Fact] public void IndependentAnchorsAllowSmallError() => Assert.True(LyricsSelection.TimelinesAgree(Candidate(), Candidate("NetEase", shift: .7)));
    [Fact] public void SparseAnchorsCannotCorroborate() => Assert.False(LyricsSelection.TimelinesAgree(Candidate(count: 4), Candidate("NetEase", count: 4)));
    [Fact] public void ResolverSoloRequiresTenLines() => Assert.Null(LyricsSelection.Select([Candidate("LRCMux", count: 9)], Song).Winner);
    [Fact] public void ResolverSoloAllowsMissingAlbumWithFullSpan() => Assert.NotNull(LyricsSelection.Select([Candidate("LRCMux")], Song).Winner);
    [Fact] public void ResolverCannotOverrideExistingDirectFailure() => Assert.Null(LyricsSelection.Select([Candidate("QQ", count: 4), Candidate("LRCMux")], Song).Winner);
    [Fact] public void TrailingWatermarkIsTrimmed()
    {
        var c = Candidate(); c = c with { Document = new(c.Document.Lines.Append(new(240, "watermark")).ToArray()) };
        Assert.Equal(15, LyricsSelection.RepairTrailingOverflow(c, Song).Document.Lines.Count);
        Assert.NotNull(LyricsSelection.Select([c], Song).Winner);
    }
    [Fact] public void MostlyInvalidTimelineIsNotRepaired()
    { var c = Candidate(shift: 150); Assert.Same(c, LyricsSelection.RepairTrailingOverflow(c, Song)); }
    [Fact] public void CreditsCannotSatisfyVocalCount()
    { var c = Candidate() with { Document = new(Enumerable.Range(0, 15).Select(i => new LyricLine(i * 10, "作词：someone" + i)).ToArray()) }; Assert.Null(LyricsSelection.Select([c], Song).Winner); }
    [Theory] [InlineData("vlc.exe")] [InlineData("potplayer.exe")] [InlineData("mpv.exe")] [InlineData("bilibili.exe")]
    public void VideoPlayersAreManualOnly(string id) => Assert.False(PlayerCatalog.Allows(id, "Song", "auto"));
    [Theory] [InlineData("Zoom.exe")] [InlineData("wemeetapp.exe")] [InlineData("Discord.exe")] [InlineData("MicrosoftTeams.exe")] [InlineData("obs64.exe")]
    public void CallsCannotTriggerEvenInAllMode(string id) => Assert.False(PlayerCatalog.Allows(id, "Song", "all"));
    [Theory]
    [InlineData("chrome.exe", "Chrome")]
    [InlineData("MSEdge.exe", "Edge")]
    [InlineData("firefox.exe", "Firefox")]
    [InlineData("brave.exe", "Brave")]
    [InlineData("TheBrowserCompany.Arc", "Arc")]
    [InlineData("opera.exe", "Opera")]
    [InlineData("vivaldi.exe", "Vivaldi")]
    [InlineData("chromium.exe", "Chromium")]
    [InlineData("qqbrowser.exe", "QQ Browser")]
    [InlineData("360chrome.exe", "360 Browser")]
    [InlineData("360se.exe", "360 Browser")]
    public void BrowserAcceptsMediaSessionSong(string id, string label)
    {
        Assert.Equal(label, PlayerCatalog.BrowserLabel(id));
        Assert.True(PlayerCatalog.Allows(id, "Blinding Lights", "auto", "The Weeknd", "After Hours", 200));
        Assert.True(PlayerCatalog.Allows(id, "晴天", "auto", "周杰伦"));
        Assert.False(PlayerCatalog.Allows(id, "Song", "auto", "  "));
    }

    [Theory]
    [InlineData("Song - Bilibili")]
    [InlineData("Review - Zoom Meeting")]
    [InlineData("Google Meet")]
    [InlineData("Microsoft Teams")]
    [InlineData("Show | Netflix")]
    [InlineData("Live - Twitch")]
    [InlineData("Movie - Prime Video")]
    [InlineData("Disney+")]
    [InlineData("Hulu")]
    [InlineData("Clip - TikTok")]
    [InlineData("短视频 - 抖音")]
    public void AutoSkipsVideoAndMeetingPagesEvenWithArtist(string title) =>
        Assert.False(PlayerCatalog.Allows("chrome.exe", title, "auto", "Artist"));

    [Fact]
    public void BrowserSelectionRespectsVideoAndMusicEvidence()
    {
        Assert.Null(PlayerCatalog.BrowserLabel("spotify.exe"));
        Assert.False(PlayerCatalog.Allows("chrome.exe", "Song - Spotify", "all", "Artist", "", 901));
        Assert.True(PlayerCatalog.Allows("chrome.exe", "Netflix and Chill", "auto", "Artist", "", 900));
        Assert.False(PlayerCatalog.Allows("chrome.exe", "Song", "all", "Twitch"));
        Assert.False(PlayerCatalog.Allows("chrome.exe", "Video - YouTube", "auto", "Channel"));
        Assert.True(PlayerCatalog.Allows("chrome.exe", "Song - YouTube", "auto", "Artist - Topic"));
        Assert.True(PlayerCatalog.Allows("chrome.exe", "Song - YouTube", "auto", "ArtistVEVO"));
        Assert.True(PlayerCatalog.Allows("chrome.exe", "Song - YouTube", "auto", "Artist", "Album"));
        Assert.False(PlayerCatalog.Allows("chrome.exe", "Video - YouTube", "youtube"));
        Assert.False(PlayerCatalog.Allows("chrome.exe", "Song - Bilibili", "youtube", "Artist"));
        Assert.True(PlayerCatalog.Allows("chrome.exe", "Song - Bilibili", "bilibili", "Artist"));
        Assert.True(PlayerCatalog.Allows("chrome.exe", "Artist - Song", "youtube"));
        Assert.True(PlayerCatalog.Allows("chrome.exe", "Song", "youtube", "Artist"));
        Assert.True(PlayerCatalog.Allows("chrome.exe", "Song", "youtube", "", "YouTube Music"));
    }

    [Fact] public void BrowserRequiresMusicIdentity() { Assert.False(PlayerCatalog.Allows("chrome.exe", "Video - YouTube", "auto")); Assert.True(PlayerCatalog.Allows("chrome.exe", "Song - YouTube Music", "auto")); }
    [Fact] public void CatalogContains36Profiles() => Assert.True(PlayerCatalog.Players.Length >= 36);
    [Fact] public void UnknownSourceDurationIsRejected() => Assert.Equal("source_duration_unknown", LyricsSelection.Rejection(Candidate() with { Duration = 0 }, Song));

    [Fact]
    public void UnknownDurationUsesUniqueCrossSourceConsensusDespiteOutlier()
    {
        var track = new Track("Song", "Artist", "Album", 0, Platform: "netease");
        LyricsCandidate Source(string provider, string platform, double duration, double shift = 0) =>
            new(provider, platform, provider + "-id", "Song", "Artist", "Album", duration,
                new(Enumerable.Range(0, 14).Select(i => new LyricLine(i * 18 + shift, $"Shared vocal line {i}")).ToArray()),
                MatcherScore: provider == "NetEase" ? 100 : 96);

        var decision = LyricsSelection.Select([
            Source("NetEase", "netease", 269.8),
            Source("QQ", "qq", 269.0),
            Source("Kugou", "kugou", 269.7),
            Source("LRCLIB", "lrclib", 262.0, 20)
        ], track);

        Assert.Equal("selected", decision.Reason);
        Assert.Equal("NetEase", decision.Winner?.Provider);
        Assert.NotEqual("unknown_duration_ambiguous", decision.Reason);
    }

    [Fact]
    public void UnknownDurationConflictingConsensusClustersStayAmbiguous()
    {
        var track = new Track("Song", "Artist", "Album", 0, Platform: "netease");
        LyricsCandidate Source(string provider, string platform, double duration, double shift) =>
            new(provider, platform, provider + "-id", "Song", "Artist", "Album", duration,
                new(Enumerable.Range(0, 14).Select(i => new LyricLine(i * 18 + shift, $"Shared vocal line {i}")).ToArray()), 96);

        var decision = LyricsSelection.Select([
            Source("NetEase", "netease", 269.8, 0),
            Source("QQ", "qq", 269.0, 0),
            Source("Kugou", "kugou", 269.7, 40),
            Source("LRCLIB", "lrclib", 269.2, 40)
        ], track);

        Assert.Null(decision.Winner);
        Assert.Equal("unknown_duration_ambiguous", decision.Reason);
    }

    [Fact]
    public async Task SodaLiveVerifiedCandidateReturnsImmediatelyWithoutWaitingForSlowSources()
    {
        var track = Song with { Platform = "soda" };
        var soda = new TestSource("Soda", async (_, ct) =>
        {
            await Task.Delay(50, ct);
            var lines = Enumerable.Range(0, 15).Select(i =>
                new LyricLine(i * 10, $"Vocal phrase number {i}", Words: [new(i * 10, i * 10 + 1, "Vocal")])).ToArray();
            return new LyricsCandidate("Soda", "soda", "live-id", track.Title, track.Artist, track.Album,
                track.Duration, new(lines), 100, LiveIdentityVerified: true);
        });
        var slow = new TestSource("LRCLIB", async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return null;
        });
        var stopwatch = Stopwatch.StartNew();

        var result = await new LyricsEngine(new ILyricsSource[] { soda, slow }).FindAsync(track, CancellationToken.None);

        stopwatch.Stop();
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(1));
        Assert.Equal("Soda", result.Decision.Winner?.Provider);
    }

    [Fact]
    public async Task NetEaseLiveVerifiedUnknownDurationReturnsImmediatelyWithRealDuration()
    {
        var track = new Track("皇家蓝(ft. Rapeter)", "程思源", "", 0, Platform: "netease");
        var netEase = new TestSource("NetEase", async (_, ct) =>
        {
            await Task.Delay(50, ct);
            return new LyricsCandidate("NetEase", "netease", "2633757005", track.Title, "程思源, Rapeter", "皇家蓝",
                218.571, new([new(10, "First fixture line"), new(160, "Last fixture line")]),
                100, LiveIdentityVerified: true);
        });
        var slow = new TestSource("LRCLIB", async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return null;
        });
        var stopwatch = Stopwatch.StartNew();

        var result = await new LyricsEngine([netEase, slow]).FindAsync(track, CancellationToken.None);

        stopwatch.Stop();
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(1), $"Lookup took {stopwatch.Elapsed}.");
        Assert.Equal(218.571, result.Decision.EstimatedDuration);
        Assert.Equal("NetEase", result.Decision.Winner?.Provider);
    }

    [Fact]
    public void UnknownDurationRankedKeepsClearTopMatchDespiteLowerScoredVariantDuration()
    {
        var track = new Track("Song", "Artist", "Album", 0, Platform: "netease");
        var original = new LyricsCandidate("NetEase", "netease", "original", "Song", "Artist", "Album", 200,
            new(Enumerable.Range(0, 15).Select(i => new LyricLine(i * 10, $"Vocal phrase {i}")).ToArray()), 100);
        var variant = original with { Id = "variant", Duration = 230, MatcherScore = 85 };
        var ranked = RankingProbe.RankCandidates(track, [original, variant]);
        Assert.NotEmpty(ranked);
        Assert.Equal("original", ranked[0].Id);

        var sameScoreVariant = variant with { MatcherScore = 100, Id = "same-score-variant" };
        Assert.Empty(RankingProbe.RankCandidates(track, [original, sameScoreVariant]));
    }

    private sealed class TestSource(string name, Func<Track, CancellationToken, Task<LyricsCandidate?>> fetch) : ILyricsSource
    {
        public string Name { get; } = name;
        public Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken) => fetch(track, cancellationToken);
    }

    private sealed class RankingProbe(HttpClient client) : HttpLyricsSource(client)
    {
        public override string Name => "Probe";
        public override Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken) =>
            Task.FromResult<LyricsCandidate?>(null);
        public static IReadOnlyList<LyricsCandidate> RankCandidates(Track track, IEnumerable<LyricsCandidate> candidates) =>
            Ranked(track, candidates);
    }

    [Fact] public void EmptyLinesNeverMatchInstrumental() => Assert.Null(LyricsSelection.Select([Candidate() with { Document = new([]) }], Song).Winner);
    [Fact] public void AlbumSuffixMatches() => Assert.True(TrackMatcher.AlbumMatches("After Hours", Song with { Album = "After Hours - Single" }));
    [Fact] public void WithInsideSongTitleIsNotCollaborator()
    {
        var t = MediaMetadataSanitizer.Clean(new("작은 것들을 위한 시 (Boy With Luv)", "BTS", "", 200));
        Assert.Equal("작은 것들을 위한 시 (Boy With Luv)", t.Title); Assert.Equal("BTS", t.Artist);
    }
    [Fact] public async Task QqSearchSendsChineseUtf8AndParsesLyrics()
    {
        using var handler = new QqHandler(); using var client = new HttpClient(handler);
        var source = new QqSource(client);
        var candidate = await source.FetchAsync(new("七里香", "周杰伦", "七里香", 299), CancellationToken.None);
        Assert.NotNull(candidate); Assert.Equal("窗外的麻雀", candidate.Document.Lines[0].Text);
        Assert.Contains("七里香", handler.Body, StringComparison.Ordinal);
    }
    private sealed class QqHandler : HttpMessageHandler
    {
        public string Body { get; private set; } = "";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Post)
            {
                Body = await request.Content!.ReadAsStringAsync(cancellationToken);
                Assert.Equal("application/json", request.Content.Headers.ContentType!.ToString());
                return new(System.Net.HttpStatusCode.OK) { Content = new StringContent("""{"req_1":{"data":{"body":{"song":{"list":[{"mid":"mid","title":"七里香","singer":[{"name":"周杰伦"}],"album":{"name":"七里香"},"interval":299}]}}}}}""") };
            }
            return new(System.Net.HttpStatusCode.OK) { Content = new StringContent("""{"lyric":"[00:27.74]窗外的麻雀"}""") };
        }
    }
    [Fact]
    public async Task NetEaseCoverDoesNotMatchTheOriginalTrack()
    {
        using var handler = new NetEaseCoverHandler();
        using var client = new HttpClient(handler);
        var candidate = await new NetEaseSource(client).FetchAsync(Song with { Album = "Original Album" }, CancellationToken.None);

        Assert.Null(candidate);
        Assert.Equal(0, handler.LyricRequests);
    }

    [Theory]
    [InlineData("""{"code":400}""", false)]
    [InlineData("""{"code":200,"result":{"songs":[]}}""", false)]
    [InlineData("""{"code":400}""", true)]
    public async Task NetEaseSearchFallsBackToPcEndpoints(string initialReply, bool cloudSearchFails)
    {
        using var handler = new NetEaseFallbackHandler(initialReply, cloudSearchFails);
        using var client = new HttpClient(handler);

        var candidate = await new NetEaseSource(client).FetchAsync(Song, CancellationToken.None);

        Assert.NotNull(candidate);
        Assert.Equal("123", candidate.Id);
        Assert.Equal(LyricsEvidence.TimedLyrics, candidate.Evidence);
        Assert.Equal("Vocal line", Assert.Single(candidate.Document.Lines).Text);
        string[] expectedPaths = cloudSearchFails
            ? ["/api/search/get", "/api/cloudsearch/pc", "/api/search/get/web", "/api/song/lyric/v1"]
            : ["/api/search/get", "/api/cloudsearch/pc", "/api/song/lyric/v1"];
        Assert.Equal(expectedPaths, handler.Paths);
    }

    [Fact]
    public async Task NetEaseSearchPrefersLastWorkingEndpointAndSwitchesAfterFailure()
    {
        using var handler = new NetEaseFallbackHandler("""{"code":400}""", cloudSearchFails: false)
        {
            InitialStatusCode = System.Net.HttpStatusCode.BadRequest
        };
        using var client = new HttpClient(handler);
        var source = new NetEaseSource(client);

        Assert.NotNull(await source.FetchAsync(Song, CancellationToken.None));
        Assert.Equal(new[] { "/api/search/get", "/api/cloudsearch/pc", "/api/song/lyric/v1" }, handler.Paths);

        handler.Paths.Clear();
        Assert.NotNull(await source.FetchAsync(Song, CancellationToken.None));
        Assert.Equal(new[] { "/api/cloudsearch/pc", "/api/song/lyric/v1" }, handler.Paths);

        handler.Paths.Clear();
        handler.CloudSearchFails = true;
        Assert.NotNull(await source.FetchAsync(Song, CancellationToken.None));
        Assert.Equal(new[] { "/api/cloudsearch/pc", "/api/search/get/web", "/api/song/lyric/v1" }, handler.Paths);

        handler.Paths.Clear();
        Assert.NotNull(await source.FetchAsync(Song, CancellationToken.None));
        Assert.Equal(new[] { "/api/search/get/web", "/api/song/lyric/v1" }, handler.Paths);
    }

    private sealed class NetEaseFallbackHandler(string initialReply, bool cloudSearchFails) : HttpMessageHandler
    {
        public List<string> Paths { get; } = [];
        public System.Net.HttpStatusCode InitialStatusCode { get; init; } = System.Net.HttpStatusCode.OK;
        public bool CloudSearchFails { get; set; } = cloudSearchFails;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            Paths.Add(path);
            if (path is "/api/cloudsearch/pc" or "/api/search/get/web")
            {
                Assert.Equal("os=pc; appver=1.5.0.75771;", Assert.Single(request.Headers.GetValues("Cookie")));
                Assert.Contains("Chrome/124.0.0.0", request.Headers.UserAgent.ToString());
            }
            else
            {
                Assert.False(request.Headers.Contains("Cookie"));
            }

            if (path == "/api/cloudsearch/pc" && CloudSearchFails)
                return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.Forbidden));

            var body = path switch
            {
                "/api/search/get" => initialReply,
                "/api/cloudsearch/pc" => """
                    {"code":200,"result":{"songs":[{"id":123,"name":"Song","ar":[{"name":"Artist"}],"al":{"name":"Release"},"dt":200000}]}}
                    """,
                "/api/search/get/web" => """
                    {"code":200,"result":{"songs":[{"id":123,"name":"Song","artists":[{"name":"Artist"}],"album":{"name":"Release"},"duration":200000}]}}
                    """,
                "/api/song/lyric/v1" => """{"code":200,"lrc":{"lyric":"[00:10.00]Vocal line"}}""",
                _ => throw new NotSupportedException(path)
            };
            var statusCode = path == "/api/search/get" ? InitialStatusCode : System.Net.HttpStatusCode.OK;
            return Task.FromResult(new HttpResponseMessage(statusCode) { Content = new StringContent(body) });
        }
    }

    private sealed class NetEaseCoverHandler : HttpMessageHandler
    {
        public int LyricRequests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            const string search = """
                {"result":{"songs":[{"id":123,"name":"Song","ar":[{"name":"Cover Artist"}],
                "al":{"name":"Cover Album"},"dt":200000,"originSongSimpleData":{"name":"Song",
                "artists":[{"name":"Artist"}],"albumMeta":{"name":"Original Album"}}}]}}
                """;
            const string lyric = """{"lrc":{"lyric":"[00:10.00]Cover recording lyrics"}}""";
            if (request.Method == HttpMethod.Get) LyricRequests++;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(request.Method == HttpMethod.Post ? search : lyric)
            });
        }
    }

    [Fact] public void InvalidRichWordEndDowngradesOnlyThatLine()
    {
        var doc = LyricParser.ParseRich("[10000,1000]<0,2000,0>Hello\n[12000,1000]<0,1000,0>World", true);
        Assert.Equal(2, doc.Lines.Count); Assert.Null(doc.Lines[0].Words); Assert.Single(doc.Lines[1].Words!);
    }

    // === Mac 4f79bc4 4-Rule Precision Sprint Parity Tests ===

    [Fact]
    public void NetEasePureMusicVetoesGenericFakeLyrics()
    {
        var track = new Track("River Flows In You", "Yiruma", "First Love", 188, Platform: "apple");
        var neteasePure = new LyricsCandidate("NetEase", "netease", "123", "River Flows In You", "Yiruma", "First Love", 188,
            new([]), 100, Evidence: LyricsEvidence.Instrumental);
        var fakeVocals = new LyricsCandidate("QQ", "qq", "qq1", "River Flows In You", "Yiruma", "First Love", 188,
            new(Enumerable.Range(0, 15).Select(i => new LyricLine(i * 10, $"Fake lyric line {i}")).ToArray()), 100);

        var decision = LyricsSelection.Select([neteasePure, fakeVocals], track);
        Assert.Null(decision.Winner);
        Assert.Equal("instrumental_recording", decision.Reason);
    }

    [Fact]
    public void StrongerVerifiedVocalBeatsNetEasePureMusic()
    {
        var track = new Track("Song", "Artist", "Album", 200, Platform: "spotify", NativeId: "sp123");
        var neteasePure = new LyricsCandidate("NetEase", "netease", "999", "Song", "Artist", "Album", 200,
            new([]), 100, Evidence: LyricsEvidence.Instrumental); // Tier 3
        var spotifyExact = new LyricsCandidate("Spotify", "spotify", "sp123", "Song", "Artist", "Album", 200,
            new(Enumerable.Range(0, 15).Select(i => new LyricLine(i * 10, $"Verified vocal line {i}")).ToArray()), 100); // Tier 1

        var decision = LyricsSelection.Select([neteasePure, spotifyExact], track);
        Assert.NotNull(decision.Winner);
        Assert.Equal("Spotify", decision.Winner.Provider);
    }

    [Fact]
    public void StandaloneInstrumentalNoticeNeverCountsAsVocalAnchor()
    {
        var track = new Track("Kiss the Rain", "Yiruma", "", 256);
        var noticeCand = new LyricsCandidate("QQ", "qq", "q1", "Kiss the Rain", "Yiruma", "", 256,
            new([new LyricLine(0, "纯音乐，请欣赏")]), 100);
        Assert.Empty(LyricsSelection.Anchors(noticeCand));
        Assert.Equal("instrumental_notice", LyricsSelection.Rejection(noticeCand, track));
        Assert.Null(LyricsSelection.Select([noticeCand], track).Winner);
    }

    [Fact]
    public void KugouUgcRejectedSoloButAcceptedWhenCorroborated()
    {
        var ugc = Candidate("Kugou") with { Evidence = LyricsEvidence.UserContribution };
        var soloDecision = LyricsSelection.Select([ugc], Song);
        Assert.Null(soloDecision.Winner);
        Assert.Equal("unverified_user_contribution", soloDecision.Rejected["Kugou"]);

        var qqDirect = Candidate("QQ");
        var backedDecision = LyricsSelection.Select([ugc, qqDirect], Song);
        Assert.NotNull(backedDecision.Winner);
    }

    [Fact]
    public void ResolverSoloEmptyAlbumRequiresSourceTrackId()
    {
        var noIdMux = Candidate("LRCMux") with { Id = "" };
        Assert.Null(LyricsSelection.Select([noIdMux], Song).Winner);

        var withIdMux = Candidate("LRCMux") with { Id = "1824045033" };
        Assert.NotNull(LyricsSelection.Select([withIdMux], Song).Winner);

        Assert.Equal("1824045033", LrcMuxSource.ExtractSourceTrackId("https://music.163.com/#/song?id=1824045033", "netease"));
        Assert.Equal("4cOdK2wGLETKBW3PvgPWqT", LrcMuxSource.ExtractSourceTrackId("https://open.spotify.com/track/4cOdK2wGLETKBW3PvgPWqT", "spotify"));
    }

    [Fact]
    public void DirtyYouTubeTitlePreservesHyphenTitleAndLiveMarker()
    {
        var hyphenSong = MediaMetadataSanitizer.Clean(new("烏 - Raven", "Ado", "", 210, IsMusicVideo: true, Platform: "youtube"));
        Assert.Equal("烏 - Raven", hyphenSong.Title);
        Assert.Equal("Ado", hyphenSong.Artist);

        var multiHyphen = MediaMetadataSanitizer.Clean(new("LiSA - 残酷な夜に輝け - Shine in the Cruel Night (Official Video)", "LiSA", "", 230, IsMusicVideo: true, Platform: "youtube"));
        Assert.Equal("残酷な夜に輝け - Shine in the Cruel Night", multiHyphen.Title);
        Assert.Equal("LiSA", multiHyphen.Artist);

        var liveMarked = MediaMetadataSanitizer.Clean(new("Artist - Song (Live Video) - YouTube Music", "Artist", "", 240));
        Assert.Contains("Live", liveMarked.Title, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EmptyAlbumStudioRejectsConcertAlbums()
    {
        var studio = new Track("少女的祈禱", "杨千嬅", "", 212);
        Assert.Equal("album_version_mismatch", TrackMatcher.IdentityRejection(studio, "少女的祈禱", "杨千嬅", "杨千嬅演唱会2010"));
        Assert.Equal("album_version_mismatch", TrackMatcher.IdentityRejection(studio with { IsMusicVideo = true }, "少女的祈禱", "杨千嬅", "Live at Coliseum"));
    }

    [Fact]
    public void LocalizedSoundtrackBillingAndChineseAmpersandAndContextualCleanNormalize()
    {
        var ost = new Track("告白 (电视剧《偷偷藏不住》心动曲)", "汪苏泷 & 赵露思", "", 220);
        Assert.Equal("告白 汪苏泷 赵露思", TrackMatcher.SearchQuery(ost));
        Assert.Equal(TrackMatcher.ParseTitle("告白").Name, TrackMatcher.ParseTitle("告白 (電視劇《偷偷藏不住》心動曲)").Name);

        // Contextual 乾淨 -> 干净 while preserving 乾隆
        Assert.Equal(TrackMatcher.Normalize("干净"), TrackMatcher.Normalize("乾淨"));
        Assert.NotEqual(TrackMatcher.Normalize("乾隆"), TrackMatcher.Normalize("干隆"));

        // Girls' Generation / SNSD / 소녀시대 -> 少女时代
        Assert.Equal(TrackMatcher.ArtistKey("少女时代"), TrackMatcher.ArtistKey("Girls' Generation"));
        Assert.Equal(TrackMatcher.ArtistKey("少女时代"), TrackMatcher.ArtistKey("SNSD"));
        Assert.Equal(TrackMatcher.ArtistKey("少女时代"), TrackMatcher.ArtistKey("소녀시대"));
    }

    [Fact]
    public void ParsePlainSkipsMetadataHeadersAndCredits()
    {
        const string text = "\uFEFF" + """
            {"code":200}
            [ti:Song]
            [ar:Artist]
            [al:Release]
            [by:Provider]
            作词：Someone
            作曲 Someone
            Arranged by: Someone
            First vocal line
            [noise]Second vocal line
            Third vocal line
            Fourth vocal line
            Fifth vocal line
            Sixth vocal line
            """;

        var document = LyricParser.ParsePlain(text);

        Assert.Equal(6, document.Lines.Count);
        Assert.All(document.Lines, line => Assert.Equal(-1, line.Start));
        Assert.False(document.HasTimingAnomaly);
    }

    [Fact]
    public void ParsePlainRejectsTimestampedLrc()
    {
        var document = LyricParser.ParsePlain("""
            [00:01]This must not be plain
            First vocal line
            Second vocal line
            Third vocal line
            Fourth vocal line
            Fifth vocal line
            Sixth vocal line
            """);

        Assert.Empty(document.Lines);
    }

    [Fact]
    public void ParsePlainRequiresSixVocalLines()
    {
        var document = LyricParser.ParsePlain("""
            First line
            Second line
            Third line
            Fourth line
            Fifth line
            """);

        Assert.Empty(document.Lines);
    }

    [Fact]
    public void TimedLyricsBeatPlainLyricsAndPlainLyricsProvideFallback()
    {
        var track = new Track("Song", "Artist", "Release", 0, Platform: "netease");

        var plain = new LyricsCandidate(
            "NetEase",
            "netease",
            "plain-id",
            "Song",
            "Artist",
            "Release",
            180,
            LyricParser.ParsePlain("""
                First vocal line
                Second vocal line
                Third vocal line
                Fourth vocal line
                Fifth vocal line
                Sixth vocal line
                """),
            MatcherScore: 90,
            Evidence: LyricsEvidence.PlainLyrics);

        var timed = plain with
        {
            Id = "timed-id",
            Duration = 180,
            Document = new(Enumerable.Range(0, 12)
                .Select(i => new LyricLine(i * 15, $"Timed vocal line {i}"))
                .ToArray()),
            Evidence = LyricsEvidence.TimedLyrics
        };

        var timedDecision = LyricsSelection.Select([plain, timed], track);
        Assert.Equal("timed-id", timedDecision.Winner?.Id);
        Assert.Equal("selected", timedDecision.Reason);

        var plainDecision = LyricsSelection.Select([plain], track);
        Assert.Equal("plain-id", plainDecision.Winner?.Id);
        Assert.Equal("selected", plainDecision.Reason);
        Assert.Equal(LyricsEvidence.PlainLyrics, plainDecision.Winner?.Evidence);
    }

    [Fact]
    public void NetEaseUnknownDurationAcceptsTitleDerivedAlbumStem()
    {
        var track = new Track("破茧 (running to the top)", "ONE YANG", "破茧", 0, Platform: "netease");

        var candidate = new LyricsCandidate(
            "NetEase",
            "netease",
            "3343666266",
            "破茧 (running to the top)",
            "ONE YANG",
            "破茧（钢琴版）",
            154.5,
            new(Enumerable.Range(0, 15)
                .Select(i => new LyricLine(i * 10, $"Vocal phrase {i}"))
                .ToArray()),
            MatcherScore: 85);

        var decision = LyricsSelection.Select([candidate], track);

        Assert.NotNull(decision.Winner);
        Assert.Equal("3343666266", decision.Winner.Id);
        Assert.Equal("selected", decision.Reason);
    }

    [Theory]
    [InlineData("Six Feet Under", "Billie Eilish", "Six Feet Under", "Billie Eilish")]
    [InlineData("破茧（running to the top）", "ONE YANG", "破茧 (running to the top)", "ONE YANG")]
    [InlineData("皇家蓝(ft. Rapeter)", "程思源", "皇家蓝", "程思源, Rapeter")]
    public void NetEaseUnknownDurationAndMissingAlbumSelectsFullTimedLyrics(
        string title, string artist, string sourceTitle, string sourceArtist)
    {
        var track = new Track(title, artist, "", 0, Platform: "netease");
        const double duration = 200;
        var candidate = new LyricsCandidate("NetEase", "netease", "123", sourceTitle, sourceArtist, sourceTitle, duration,
            new(Enumerable.Range(0, 15).Select(i => new LyricLine(5 + i * 12, $"Vocal phrase {i}")).ToArray()),
            TrackMatcher.Score(track, sourceTitle, sourceArtist, duration), Evidence: LyricsEvidence.TimedLyrics);

        var decision = LyricsSelection.Select([candidate], track);

        Assert.Equal("selected", decision.Reason);
        Assert.Equal("NetEase", decision.Winner?.Provider);
        Assert.Equal(LyricsEvidence.TimedLyrics, decision.Winner?.Evidence);
    }

    [Fact]
    public void UnknownDurationStillRejectsUnrelatedRelease()
    {
        var track = new Track("破茧", "ONE YANG", "Release", 0, Platform: "netease");

        var candidate = new LyricsCandidate(
            "NetEase",
            "netease",
            "wrong-release",
            "破茧",
            "ONE YANG",
            "Wrong release",
            154.5,
            new(Enumerable.Range(0, 15)
                .Select(i => new LyricLine(i * 10, $"Vocal phrase {i}"))
                .ToArray()),
            MatcherScore: 85);

        var decision = LyricsSelection.Select([candidate], track);

        Assert.Null(decision.Winner);
    }
}
