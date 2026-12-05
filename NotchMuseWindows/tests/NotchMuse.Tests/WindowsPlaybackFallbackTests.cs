using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Text;
using NotchMuse.Core;
using NotchMuse.Sources;
using Xunit;

namespace NotchMuse.Tests;

public sealed class WindowsPlaybackFallbackTests
{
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
    [InlineData("音乐 BEYOND - Amani - 酷狗")]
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

    private sealed class EstimatedTimelineKugouHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? "";

            if (path.Contains("/api/v3/search/song", StringComparison.Ordinal))
            {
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
