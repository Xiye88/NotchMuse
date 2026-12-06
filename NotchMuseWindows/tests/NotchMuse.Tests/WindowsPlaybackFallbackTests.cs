using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using NotchMuse.Core;
using NotchMuse.Sources;
using Xunit;

namespace NotchMuse.Tests;

public sealed class WindowsPlaybackFallbackTests
{
    private static readonly DateTimeOffset TimelineStart = new(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ZeroSmtcRateAdvancesAtNormalSpeed()
    {
        var tracker = new PlaybackTimelineTracker();
        tracker.ObserveSmtc("Edge|track", true, 10, 220, 0.0, TimelineStart, TimelineStart);

        Assert.Equal(1.0, tracker.Rate);
        Assert.Equal(12.0, tracker.CurrentPosition(TimelineStart.AddSeconds(2), 220));
    }

    [Fact]
    public void SmtcPositionExtrapolatesFromLastUpdatedTimeAtThePlaybackRate()
    {
        var tracker = new PlaybackTimelineTracker();
        var now = TimelineStart.AddSeconds(4);
        tracker.ObserveSmtc("Edge|track", true, 10, 220, 1.5, TimelineStart, now);

        Assert.Equal(16.0, tracker.CurrentPosition(now, 220));
        Assert.Equal(19.0, tracker.CurrentPosition(now.AddSeconds(2), 220));
    }

    [Fact]
    public void FrozenEdgeTimelineKeepsTheLocalClockAdvancing()
    {
        var tracker = new PlaybackTimelineTracker();
        for (var second = 0; second <= 4; second++)
        {
            var now = TimelineStart.AddSeconds(second);
            tracker.ObserveSmtc("Edge|track", true, 0.02, 220, 0.0, now, now);
            Assert.Equal(second + 0.02, tracker.CurrentPosition(now, 220), 2);
        }

        Assert.True(tracker.IsFrozenTimeline);
        Assert.Equal("smtc_frozen_est", tracker.TimelineMode);
    }

    [Fact]
    public void LocalSeekSurvivesSubsequentFrozenEdgeTimelineUpdates()
    {
        var tracker = new PlaybackTimelineTracker();
        tracker.ObserveSmtc("Edge|track", true, 0.02, 220, 0.0, TimelineStart, TimelineStart);
        var seekAt = TimelineStart.AddSeconds(3);
        tracker.ObserveSmtc("Edge|track", true, 0.02, 220, 0.0, TimelineStart, seekAt);
        tracker.ApplyUserSeek(42, 220, seekAt, keepLocalOverride: true);

        for (var second = 1; second <= 3; second++)
        {
            var now = seekAt.AddSeconds(second);
            tracker.ObserveSmtc("Edge|track", true, 0.02, 220, 0.0, now, now);
            Assert.Equal(42.0 + second, tracker.CurrentPosition(now, 220));
        }

        Assert.True(tracker.IsFrozenTimeline);
        Assert.True(tracker.HasLocalClockOverride);
        Assert.Equal("smtc_local_override", tracker.TimelineMode);
    }

    [Fact]
    public void NetEaseEapiEncryptsToDeterministicUppercaseHex()
    {
        const string path = "/api/song/lyric";
        var data = new Dictionary<string, string> { ["id"] = "1887917182", ["lv"] = "-1" };
        const string expected =
            "9B1595479B79266065903BA79E9883029338432CD7D98D1A3626E997A2C53121F" +
            "13D3334D65C67FFFA1FA23874EAFF9AF0ADEF93D79EE4AA461B89A4B90949E6DD" +
            "BC67A1C50712A3A59318C1439E240E2AFF33DD13B7FEF792AFD8C7A2572429022" +
            "BD6F725C22F4617052367CA2D30D2";

        Assert.Equal(expected, NetEaseEapiHelper.EncryptParams(path, data)["params"]);
        Assert.Equal(expected, NetEaseEapiHelper.EncryptParams(path, data)["params"]);
    }

    [Fact]
    public void QqMobileSearchStripsHighlightsAndFlattensGroupedSongs()
    {
        var json = JsonNode.Parse("""
            {
              "req_1": { "data": { "body": { "item_song": [
                {
                  "mid": "parent", "title": "<em>Amani</em>", "interval": 290,
                  "singer": [{ "name": "<em>BEYOND</em>" }], "album": { "name": "<em>Album</em>" },
                  "grp": [
                    { "mid": "child", "title": "<em>Amani</em> (Live)", "interval": 310,
                      "singer": [{ "name": "BEYOND" }] }
                  ]
                }
              ] } } }
            }
            """);

        var songs = QqSource.ParseMobileSongs(new Track("Amani", "BEYOND", "", 290), json);

        Assert.Collection(songs,
            song =>
            {
                Assert.Equal("parent", song.Id);
                Assert.Equal("Amani", song.Title);
                Assert.Equal("BEYOND", song.Artist);
                Assert.Equal("Album", song.Album);
            },
            song =>
            {
                Assert.Equal("child", song.Id);
                Assert.Equal("Amani (Live)", song.Title);
                Assert.Equal(310.0, song.Duration);
            });
    }

    [Theory]
    [InlineData("浪漫主义", "姜云升", "NetEase", "netease", 216.75)]
    [InlineData("Amani", "BEYOND", "Kugou", "kugou", 290.58)]
    public void BestEffortAcceptsSingleSourceDomesticLyrics(string title, string artist, string provider, string platform, double duration)
    {
        var track = new Track(title, artist, "", 0, EstimatedTimeline: true);
        var candidate = Candidate(provider, platform, "track-id", title, artist, duration);

        Assert.True(BestEffortLyricsMatcher.Score(track, candidate, requireLyrics: true) >= 60);
        Assert.Same(candidate, BestEffortLyricsMatcher.SelectBest(track, [candidate]));
    }

    [Fact]
    public void BestEffortRejectsExplicitInstrumentalsAndPureMusicNotices()
    {
        var track = new Track("Amani", "BEYOND", "", 290.58);
        var candidate = Candidate("Kugou", "kugou", "track-id", track.Title, track.Artist, track.Duration);
        var notice = candidate with { Document = new([new LyricLine(1, "纯音乐请欣赏")]) };
        var instrumental = candidate with { Evidence = LyricsEvidence.Instrumental };

        Assert.Equal(0, BestEffortLyricsMatcher.Score(track with { Title = "Amani (Instrumental)" }, candidate, requireLyrics: true));
        Assert.Equal(0, BestEffortLyricsMatcher.Score(track, notice, requireLyrics: true));
        Assert.Equal(0, BestEffortLyricsMatcher.Score(track, instrumental, requireLyrics: true));
        Assert.Null(BestEffortLyricsMatcher.SelectBest(track, [notice, instrumental]));
    }

    [Fact]
    public async Task StrictCacheMissDoesNotSuppressBestEffortCandidate()
    {
        using var client = new HttpClient();
        var track = new Track("Amani", "BEYOND", "", 290.58);
        var candidate = Candidate("Kugou", "kugou", "track-id", track.Title, track.Artist, track.Duration)
            with { Evidence = LyricsEvidence.UserContribution };
        var engine = new LyricsEngine([new StubLyricsSource(client, "Kugou", null, candidate)]);

        var strict = await engine.FindAsync(track, CancellationToken.None);
        var fallback = await engine.FindAsync(track, CancellationToken.None, allowBestEffortFallback: true);
        var strictCached = await engine.FindAsync(track, CancellationToken.None);
        var fallbackCached = await engine.FindAsync(track, CancellationToken.None, allowBestEffortFallback: true);

        Assert.Null(strict.Decision.Winner);
        Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<LyricsCandidate>>(strict.Candidates));
        Assert.Equal("best_effort_selected", fallback.Decision.Reason);
        Assert.Same(candidate, fallback.Decision.Winner);
        Assert.Same(candidate, Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<LyricsCandidate>>(fallback.Candidates)));
        Assert.True(strictCached.Cached);
        Assert.Null(strictCached.Decision.Winner);
        Assert.True(fallbackCached.Cached);
        Assert.Same(candidate, fallbackCached.Decision.Winner);
    }

    [Fact]
    public async Task BestEffortReturnsDomesticCandidatesAfterGraceWithoutWaitingForLrclib()
    {
        using var client = new HttpClient();
        var track = new Track("Amani", "BEYOND", "", 290.58);
        var kugou = Candidate("Kugou", "kugou", "kugou-id", track.Title, track.Artist, track.Duration);
        var qq = Candidate("QQ", "qq", "qq-id", track.Title, track.Artist, track.Duration + 6);
        var engine = new LyricsEngine([
            new StubLyricsSource(client, "LRCLIB", null, waitForCancellation: true),
            new StubLyricsSource(client, "NetEase", null),
            new StubLyricsSource(client, "QQ", qq),
            new StubLyricsSource(client, "Kugou", kugou)
        ]);
        using var ct = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        var result = await engine.FindAsync(track, ct.Token, allowBestEffortFallback: true);

        Assert.Equal(new[] { "NetEase", "QQ", "Kugou" }, result.Sources.Select(source => source.Provider));
        Assert.Equal(new[] { kugou, qq }, result.Candidates);
    }

    private sealed class StubLyricsSource(HttpClient client, string name, LyricsCandidate? strict,
        LyricsCandidate? fallback = null, bool waitForCancellation = false) : HttpLyricsSource(client)
    {
        public override string Name => name;

        public override Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken) =>
            Task.FromResult(strict);

        internal override async Task<LyricsCandidate?> FetchBestEffortAsync(Track track, CancellationToken ct)
        {
            if (waitForCancellation) await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return fallback ?? strict;
        }
    }

    [Fact]
    public void NetEaseBrowserPlaylistIsAllowedForAutoAndExplicitSelection()
    {
        Assert.True(PlayerCatalog.Allows("MSEdge", "▶ 等爱", "music.163.com", "auto"));
        Assert.True(PlayerCatalog.Allows("MSEdge", "▶ 等爱", "music.163.com", "netease"));
        Assert.False(PlayerCatalog.Allows("MSEdge", "▶ 等爱", "meet.google.com", "auto"));
    }

    [Theory]
    [InlineData("music.163.com", "netease")]
    [InlineData("", "unknown")]
    public void NetEaseBrowserPlaylistMetadataIsSanitized(string artist, string expectedPlatform)
    {
        var cleaned = MediaMetadataSanitizer.Clean(new("▶ 等爱", artist, "", 251));

        Assert.Equal("等爱", cleaned.Title);
        Assert.Equal("", cleaned.Artist);
        Assert.Equal(expectedPlatform, cleaned.Platform);
    }

    [Fact]
    public void NetEaseSingleSongPageMetadataExtractsArtistFromTitle()
    {
        var cleaned = MediaMetadataSanitizer.Clean(
            new("▶ 晴天 - 周杰伦 - 单曲 - 网易云音乐", "music.163.com", "", 269));

        Assert.Equal("晴天", cleaned.Title);
        Assert.Equal("周杰伦", cleaned.Artist);
        Assert.Equal("netease", cleaned.Platform);
    }

    [Fact]
    public void ArtistlessSelectionAcceptsAnUnambiguousSingleArtistCandidate()
    {
        var track = new Track("等爱", "", "", 251, Platform: "netease");
        var candidate = Candidate("LRCLIB", "lrclib", "single", "等爱", "JShore", 251);

        var decision = LyricsSelection.Select([candidate], track);

        Assert.NotNull(decision.Winner);
        Assert.Equal("JShore", decision.Winner.Artist);
        Assert.Equal("selected", decision.Reason);
    }

    [Fact]
    public void ArtistlessSelectionRejectsDifferentArtistsAtTheSameDuration()
    {
        var track = new Track("等爱", "", "", 251, Platform: "netease");
        var jshore = Candidate("LRCLIB", "lrclib", "jshore", "等爱", "JShore", 251);
        var otherArtist = Candidate("NetEase", "netease", "other", "等爱", "Other Artist", 251);

        var decision = LyricsSelection.Select([jshore, otherArtist], track);

        Assert.Null(decision.Winner);
        Assert.Equal("no_verified_candidate", decision.Reason);
        Assert.All(decision.Rejected.Values, reason => Assert.Equal("artist_ambiguity", reason));
    }

    [Fact]
    public async Task LrclibArtistlessLookupOmitsArtistNameQueryAndSelectsSingleArtist()
    {
        using var handler = new LrclibHandler(
            """
            [
              {
                "id": 1824,
                "trackName": "等爱",
                "artistName": "JShore",
                "albumName": "",
                "duration": 251,
                "instrumental": false,
                "syncedLyrics": "[00:00.00]第一句歌词\n[00:20.00]第二句歌词\n[00:40.00]第三句歌词\n[01:00.00]第四句歌词\n[01:20.00]第五句歌词\n[01:40.00]第六句歌词\n[02:00.00]第七句歌词\n[02:20.00]第八句歌词\n[02:40.00]第九句歌词\n[03:00.00]第十句歌词\n[03:20.00]第十一句歌词\n[03:40.00]第十二句歌词"
              }
            ]
            """);

        using var client = new HttpClient(handler);
        var source = new LrclibSource(client);
        var track = new Track("等爱", "", "", 251);

        var candidate = await source.FetchAsync(track, CancellationToken.None);

        Assert.NotNull(candidate);
        Assert.Equal("JShore", candidate.Artist);
        Assert.DoesNotContain("artist_name=", handler.RequestUri.Query, StringComparison.OrdinalIgnoreCase);

        var decision = LyricsSelection.Select([candidate], track);

        Assert.NotNull(decision.Winner);
        Assert.Equal("JShore", decision.Winner.Artist);
    }

    [Theory]
    [InlineData("cloudmusic.exe", "▶ 晴天 - 周杰伦", "netease", "晴天", "周杰伦")]
    [InlineData("cloudmusic.exe", "等爱 - JShore - 网易云音乐", "netease", "等爱", "JShore")]
    [InlineData("KuGou.exe", "周杰伦 - 晴天", "kugou", "晴天", "周杰伦")]
    [InlineData("KuGou.exe", "酷狗音乐 - JShore - 等爱", "kugou", "等爱", "JShore")]
    [InlineData("QQMusic.exe", "晴天 - 周杰伦 - QQ音乐", "qq", "晴天", "周杰伦")]
    [InlineData("kwmusic.exe", "晴天 - 周杰伦", "kuwo", "晴天", "周杰伦")]
    public void DesktopWindowTitleParserParsesSupportedPlayerTitles(
        string processName,
        string windowTitle,
        string platform,
        string title,
        string artist)
    {
        var parsed = DesktopWindowTitleParser.TryParse(processName, windowTitle);

        Assert.NotNull(parsed);
        Assert.Equal(platform, parsed.Platform);
        Assert.Equal(title, parsed.Title);
        Assert.Equal(artist, parsed.Artist);
    }

    [Theory]
    [InlineData("cloudmusic.exe", "网易云音乐")]
    [InlineData("cloudmusic.exe", "迷你播放器")]
    [InlineData("cloudmusic.exe", "")]
    [InlineData("KuGou.exe", "酷狗音乐")]
    [InlineData("QQMusic.exe", "QQ音乐")]
    [InlineData("kwmusic.exe", "酷我音乐")]
    public void DesktopWindowTitleParserRejectsNonTrackTitles(
        string processName,
        string windowTitle)
    {
        Assert.Null(DesktopWindowTitleParser.TryParse(processName, windowTitle));
    }

    [Fact]
    public void EstimatedTimelineAllowsUnknownTrackDurationWithValidNetEaseCandidate()
    {
        var track = new Track(
            "晴天",
            "周杰伦",
            "",
            0,
            Platform: "netease",
            EstimatedTimeline: true);

        var candidate = Candidate("NetEase", "netease", "269", "晴天", "周杰伦", 269);

        var decision = LyricsSelection.Select([candidate], track);

        Assert.NotNull(decision.Winner);
        Assert.Equal("晴天", decision.Winner.Title);
        Assert.Equal("周杰伦", decision.Winner.Artist);
        Assert.Null(decision.Rejected.GetValueOrDefault("NetEase"));
    }

    [Fact]
    public void UnknownTrackDurationStillProducesTrackDurationUnknownWithoutEstimatedTimeline()
    {
        var track = new Track(
            "晴天",
            "周杰伦",
            "",
            0,
            Platform: "netease",
            EstimatedTimeline: false);

        var candidate = Candidate("NetEase", "netease", "269", "晴天", "周杰伦", 269);

        Assert.Equal("track_duration_unknown", LyricsSelection.Rejection(candidate, track));
    }

    [Fact]
    public void MicrosoftStoreNetEaseAumidIsAllowed()
    {
        const string aumid = "1F8B0F94.122165AE053F_j2p0p5q0044a6!App";

        Assert.True(PlayerCatalog.Allows(aumid, "晴天", "auto"));
        Assert.True(PlayerCatalog.Allows(aumid, "晴天", "netease"));
    }

    [Theory]
    [InlineData("A", 251)]
    [InlineData("等爱", 29)]
    public void ArtistlessLookupRequiresAUsableTitleAndDuration(string title, double duration)
    {
        var track = new Track(title, "", "", duration);

        Assert.False(TrackMatcher.AllowsArtistlessLookup(track));
    }

    [Theory]
    [InlineData("A", 251)]
    [InlineData("等爱", 29)]
    public void InvalidArtistlessLookupReturnsArtistMismatch(string title, double duration)
    {
        var track = new Track(title, "", "", duration);
        var candidate = Candidate("LRCLIB", "lrclib", "candidate", title, "JShore", duration);

        Assert.Equal("artist_mismatch",
            TrackMatcher.IdentityRejection(track, candidate.Title, candidate.Artist, candidate.Album, candidate.Duration));
    }

    [Theory]
    [InlineData("BEYOND - Amani - 酷狗音乐")]
    [InlineData("ni - 酷狗音乐 BEYOND - Ama")]
    [InlineData("狗音乐 BEYOND - Amani - 酷")]
    [InlineData("音乐 BEYOND - Amani - 酷狗")]
    [InlineData("乐 BEYOND - Amani - 酷狗音")]
    [InlineData("酷狗音乐 BEYOND - Amani - ")]
    [InlineData("酷狗音乐 - BEYOND - Amani")]
    [InlineData("BEYOND - Amani")]
    public void KugouMarqueeRotationsParseToTheOriginalTrack(string windowTitle)
    {
        var parsed = DesktopWindowTitleParser.TryParse("KuGou.exe", windowTitle);

        Assert.NotNull(parsed);
        Assert.Equal("kugou", parsed.Platform);
        Assert.Equal("Amani", parsed.Title);
        Assert.Equal("BEYOND", parsed.Artist);
    }

    [Fact]
    public void KugouIdleTitleIsRejected()
    {
        Assert.Null(DesktopWindowTitleParser.TryParse("KuGou.exe", "酷狗音乐"));
    }

    [Fact]
    public async Task NetEaseSearchUsesActualCoverMetadataWhenOriginSongDataIsPresent()
    {
        using var handler = new NetEaseHandler();
        using var client = new HttpClient(handler);
        var source = new NetEaseSource(client);
        var track = new Track("浪漫主义", "姜云升", "", 216.75, Platform: "netease");

        var candidate = await source.FetchAsync(track, CancellationToken.None);

        Assert.NotNull(candidate);
        Assert.Equal("1887917182", candidate.Id);
        Assert.Equal("浪漫主义", candidate.Title);
        Assert.Equal("姜云升", candidate.Artist);
        Assert.Equal(216.75, candidate.Duration, 2);
    }

    [Fact]
    public void BrowserNetEaseMetadataIsAllowedWhileYouTubeVideosAreRejected()
    {
        Assert.True(PlayerCatalog.Allows("MSEdge", "浪漫主义", "姜云升", "auto"));
        Assert.False(PlayerCatalog.Allows("chrome.exe", "Video - YouTube", "", "auto"));
        Assert.False(PlayerCatalog.Allows("chrome.exe", "Some Video - YouTube", "Channel", "auto"));
    }

    [Fact]
    public async Task EstimatedTimelineNetEaseSelectsExactTitleAcrossMultipleAlbums()
    {
        using var handler = new EstimatedTimelineNetEaseHandler();
        using var client = new HttpClient(handler);
        var source = new NetEaseSource(client);
        var track = new Track("Amani", "BEYOND", "", 0, Platform: "kugou", EstimatedTimeline: true);

        var candidate = await source.FetchAsync(track, CancellationToken.None);

        Assert.NotNull(candidate);
        Assert.Equal("Amani", candidate.Title);
    }

    [Fact]
    public async Task KugouSourcePrefersOfficialLyricsOverUgcWhenEstimatedTimeline()
    {
        using var handler = new EstimatedTimelineKugouHandler();
        using var client = new HttpClient(handler);
        var source = new KugouSource(client);
        var track = new Track("Amani", "BEYOND", "", 0, Platform: "kugou", EstimatedTimeline: true);

        var candidate = await source.FetchAsync(track, CancellationToken.None);

        Assert.NotNull(candidate);
        Assert.Equal(LyricsEvidence.TimedLyrics, candidate.Evidence);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task KugouBestEffortAcceptsDurationMismatchAndRetriesEmptySearchByTitle(bool titleOnlySearch)
    {
        using var handler = new EstimatedTimelineKugouHandler(titleOnlySearch);
        using var client = new HttpClient(handler);
        var source = new KugouSource(client);
        var track = new Track("Amani", "BEYOND", "", 300);
        string[] expectedQueries = titleOnlySearch ? ["Amani BEYOND", "Amani"] : ["Amani BEYOND"];

        Assert.Null(await source.FetchAsync(track, CancellationToken.None));
        Assert.Equal(expectedQueries, handler.SongQueries);
        handler.SongQueries.Clear();

        var candidate = await source.FetchBestEffortAsync(track, CancellationToken.None);

        Assert.NotNull(candidate);
        Assert.Equal("Amani", candidate.Title);
        Assert.True(candidate.MatcherScore < 82);
        Assert.Equal(expectedQueries, handler.SongQueries);
    }

    private sealed class EstimatedTimelineNetEaseHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (request.RequestUri?.AbsolutePath.Contains("/cloudsearch/pc", StringComparison.Ordinal) == true)
            {
                return Task.FromResult(JsonResponse(
                    """
                    {
                      "result": {
                        "songs": [
                          {
                            "id": 2001,
                            "name": "Amani",
                            "dt": 289360,
                            "ar": [{ "name": "BEYOND" }],
                            "al": { "name": "Album One" }
                          },
                          {
                            "id": 2002,
                            "name": "Amani",
                            "dt": 288160,
                            "ar": [{ "name": "BEYOND" }],
                            "al": { "name": "Album Two" }
                          },
                          {
                            "id": 2003,
                            "name": "Amani(国)",
                            "dt": 261590,
                            "ar": [{ "name": "BEYOND" }],
                            "al": { "name": "Album Three" }
                          }
                        ]
                      }
                    }
                    """));
            }

            return Task.FromResult(JsonResponse(
                """
                {
                  "lrc": {
                    "lyric": "[00:00.00]第一句歌词\n[00:20.00]第二句歌词"
                  },
                  "yrc": { "lyric": "" },
                  "tlyric": { "lyric": "" }
                }
                """));
        }

        private static HttpResponseMessage JsonResponse(string content) =>
            new(HttpStatusCode.OK)
            {
                Content = new StringContent(content)
            };
    }

    private sealed class EstimatedTimelineKugouHandler(bool titleOnlySearch = false) : HttpMessageHandler
    {
        public List<string> SongQueries { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? "";

            if (path.Contains("/api/v3/search/song", StringComparison.Ordinal))
            {
                var keyword = request.RequestUri!.Query.TrimStart('?').Split('&')
                    .Single(segment => segment.StartsWith("keyword=", StringComparison.Ordinal));
                var query = WebUtility.UrlDecode(keyword["keyword=".Length..]);
                SongQueries.Add(query);
                if (titleOnlySearch && query != "Amani")
                    return Task.FromResult(JsonResponse("""{"data":{"info":[]}}"""));

                return Task.FromResult(JsonResponse(
                    """
                    {
                      "data": {
                        "info": [
                          {
                            "hash": "song-hash",
                            "songname": "Amani",
                            "singername": "BEYOND",
                            "album_name": "BEYOND",
                            "duration": 290.58
                          }
                        ]
                      }
                    }
                    """));
            }

            if (path.Equals("/search", StringComparison.Ordinal))
            {
                return Task.FromResult(JsonResponse(
                    """
                    {
                      "candidates": [
                        {
                          "id": "ugc-id",
                          "accesskey": "ugc-key",
                          "song": "Amani",
                          "singer": "BEYOND",
                          "duration": 290580,
                          "product_from": "ugc"
                        },
                        {
                          "id": "official-id",
                          "accesskey": "official-key",
                          "song": "Amani",
                          "singer": "BEYOND",
                          "duration": 288210,
                          "product_from": "官方推荐歌词"
                        }
                      ]
                    }
                    """));
            }

            if (path.Contains("/download", StringComparison.Ordinal))
            {
                return Task.FromResult(JsonResponse(
                    $$"""
                    {
                      "content": "{{EncodeKrc("[1000,2000]<0,1000,0>Hello<1000,1000,0>world")}}"
                    }
                    """));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static string EncodeKrc(string lyric)
        {
            byte[] key =
            [
                0x40, 0x47, 0x61, 0x77, 0x5e, 0x32, 0x74, 0x47,
                0x51, 0x36, 0x31, 0x2d, 0xce, 0xd2, 0x6e, 0x69
            ];

            using var compressed = new MemoryStream();
            using (var zlib = new ZLibStream(compressed, CompressionMode.Compress, true))
                zlib.Write(Encoding.UTF8.GetBytes(lyric));

            var payload = compressed.ToArray();
            var bytes = new byte[4 + payload.Length];
            Encoding.ASCII.GetBytes("krc1").CopyTo(bytes, 0);
            payload.CopyTo(bytes, 4);

            for (var i = 4; i < bytes.Length; i++)
                bytes[i] ^= key[(i - 4) % key.Length];

            return Convert.ToBase64String(bytes);
        }

        private static HttpResponseMessage JsonResponse(string content) =>
            new(HttpStatusCode.OK)
            {
                Content = new StringContent(content)
            };
    }

    private sealed class NetEaseHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (request.RequestUri?.AbsolutePath.Contains("/cloudsearch/pc", StringComparison.Ordinal) == true)
            {
                return Task.FromResult(JsonResponse(
                    """
                    {
                      "result": {
                        "songs": [
                          {
                            "id": 1001,
                            "name": "浪漫主义小红歌",
                            "dt": 216750,
                            "ar": [{ "name": "D.KP" }],
                            "al": { "name": "Cover Album" },
                            "originSongSimpleData": {
                              "name": "浪漫主义",
                              "artists": [{ "name": "姜云升" }],
                              "albumMeta": { "name": "浪漫主义" }
                            }
                          },
                          {
                            "id": 1002,
                            "name": "浪漫主义(姜云升)",
                            "dt": 216750,
                            "ar": [{ "name": "小辉不灰" }],
                            "al": { "name": "Cover Album" },
                            "originSongSimpleData": {
                              "name": "浪漫主义",
                              "artists": [{ "name": "姜云升" }],
                              "albumMeta": { "name": "浪漫主义" }
                            }
                          },
                          {
                            "id": 1887917182,
                            "name": "浪漫主义",
                            "dt": 216750,
                            "ar": [{ "name": "姜云升" }],
                            "al": { "name": "浪漫主义" }
                          }
                        ]
                      }
                    }
                    """));
            }

            return Task.FromResult(JsonResponse(
                """
                {
                  "pureMusic": false,
                  "lrc": {
                    "lyric": "[00:00.00]第一句歌词\n[00:20.00]第二句歌词"
                  },
                  "yrc": { "lyric": "" },
                  "tlyric": { "lyric": "" }
                }
                """));
        }

        private static HttpResponseMessage JsonResponse(string content) =>
            new(HttpStatusCode.OK)
            {
                Content = new StringContent(content)
            };
    }

    private static LyricsCandidate Candidate(
        string provider,
        string platform,
        string id,
        string title,
        string artist,
        double duration)
    {
        var lines = Enumerable.Range(0, 12)
            .Select(index => new LyricLine(index * 20, $"歌词内容第 {index + 1} 句"))
            .ToArray();

        var track = new Track(title, artist, "", duration, Platform: platform);
        return new LyricsCandidate(
            provider,
            platform,
            id,
            title,
            artist,
            "",
            duration,
            new LyricDocument(lines),
            TrackMatcher.Score(track, title, artist, duration));
    }

    private sealed class LrclibHandler(string response) : HttpMessageHandler
    {
        public Uri RequestUri { get; private set; } = new("https://invalid.local/");

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri ?? RequestUri;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response)
            });
        }
    }
}
