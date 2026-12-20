using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Http;
using NotchMuse.Core;
using NotchMuse.Sources;
using Xunit;

namespace NotchMuse.Tests;

public sealed class AmllLyricsTests
{
    private const string SpotifyId = "4uLU6hMCjMI75M1A2tKUQC";
    private const string Isrc = "USAAA2600001";
    private const string IndexPath = "metadata/raw-lyrics-index.jsonl";
    private static readonly Track Spotify = new("Song", "Artist", "Request Album", 200,
        Platform: "spotify", NativeId: "spotify:track:" + SpotifyId, Isrc: Isrc);
    private static readonly string[] Vocal = ["First verse", "Next phrase", "Soft dawn", "Closing door", "Bright waves", "City lights"];
    private static readonly int[] Times = [10, 40, 70, 100, 145, 185];
    private static readonly string Body = string.Concat(Times.Zip(Vocal, (time, text) =>
        $"<p begin='{time}s' end='{time + 2}s'><span begin='{time}s' end='{time + 2}s'>{text}</span><span m:role='x-translation'>译文</span></p>"));
    private static readonly string Raw = $"<tt xmlns:m='http://www.w3.org/ns/ttml#metadata'><body dur='200s'>{Body}</body></tt>";
    private static string Payload(string artist = "Artist", string isrc = Isrc) => $$"""
        <tt xmlns:m="http://www.w3.org/ns/ttml#metadata" xmlns:amll="http://www.example.com/ns/amll">
        <head><metadata><amll:meta key="musicName" value="Song"/><amll:meta key="artists" value="{{artist}}"/>
        <amll:meta key="album" value="Single"/><amll:meta key="album" value="Request Album"/>
        <amll:meta key="spotifyId" value="{{SpotifyId}}"/><amll:meta key="isrc" value="{{isrc}}"/></metadata></head>
        <body dur="200s">{{Body}}</body></tt>
        """;
    private static readonly string Index = $$"""
        malformed row
        {"rawLyricFile":"wrong.ttml","metadata":[["musicName",["Song (Live)"]],["artists",["Artist"]],["album",["Request Album"]]]}
        {"rawLyricFile":"../unsafe.ttml","metadata":[["musicName",["Song"]],["artists",["Artist"]]]}
        {"rawLyricFile":"match.ttml","metadata":[["musicName",["Song"]],["artists",["Artist"]],["album",["Request Album"]],["isrc",["{{Isrc}}"]]]}
        """;

    [Fact]
    public void TtmlUsesNativeWordTimesAndSeparateTranslations()
    {
        var document = LyricParser.ParseTtml("""
            <tt xmlns="http://www.w3.org/ns/ttml" xmlns:m="http://www.w3.org/ns/ttml#metadata"
                xmlns:amll="http://www.example.com/ns/amll" xmlns:i="http://music.apple.com/lyric-ttml-internal">
            <head><metadata>
              <amll:meta key="artists" value="Singer"/><amll:meta key="artists" value="Guest"/>
              <amll:meta key="isrc" value="USAAA2600001"/>
              <iTunesMetadata><translations><translation type="subtitle" xml:lang="zh">
                <text for="L2">下一句<span m:role="x-bg">和声</span></text>
              </translation></translations></iTunesMetadata>
            </metadata></head>
            <body dur="8s"><div xmlns="">
              <p begin="00:00:01.000" end="00:03.0" i:key="L1"><span begin="1s" end="1.5">One</span> <span begin="1.5s" end="2.25s">ツー &amp; 三</span><span m:role="x-translation" xml:lang="en">English fallback</span><span m:role="x-translation" xml:lang="zh-CN">一 二 三</span><span m:role="x-roman">roman</span><span m:role="x-bg"><span begin="2.25s" end="3s">backing</span><span m:role="x-translation">和声</span></span></p>
              <p begin="4s" end="5s" i:key="L2">Next line</p>
              <p begin="6s" end="7s"><span begin="6s" end="7.5s">Real line time</span></p>
              <p end="8s">No begin</p>
            </div></body></tt>
            """);
        Assert.NotNull(document.Ttml);
        Assert.Equal(new[] { "Singer", "Guest" }, document.Ttml.Fields["artists"]);
        Assert.Equal(Isrc, Assert.Single(document.Ttml.Fields["isrc"]));
        Assert.Equal(8d, document.Ttml.Duration);
        Assert.Equal(new[] { "One ツー & 三", "Next line", "Real line time" }, document.Lines.Select(line => line.Text));
        Assert.Equal(new[] { new LyricWord(1, 1.5, "One"), new LyricWord(1.5, 2.25, " ツー & 三") }, document.Lines[0].Words);
        Assert.Equal("一 二 三", document.Lines[0].Translation);
        Assert.Equal("下一句", document.Lines[1].Translation);
        Assert.Empty(document.Lines[2].Words!);
        Assert.Equal(7d, document.Lines[2].End);
    }

    [Theory]
    [InlineData("<tt><body>")]
    [InlineData("<tt><body><p>Untimed</p></body></tt>")]
    [InlineData("<!DOCTYPE tt [<!ENTITY x 'wrong'>]><tt><body><p begin='1' end='2'>&x;</p></body></tt>")]
    public void InvalidOrUntimedTtmlIsEmpty(string input) => Assert.Empty(LyricParser.ParseTtml(input).Lines);

    [Theory]
    [InlineData("spotify", "spotify:track:" + SpotifyId, "spotify-lyrics/" + SpotifyId + ".ttml")]
    [InlineData("apple", "1234567890", "am-lyrics/1234567890.ttml")]
    [InlineData("netease", "12345", "ncm-lyrics/12345.ttml")]
    [InlineData("qq", "001QqIDabc", "qq-lyrics/001QqIDabc.ttml")]
    [InlineData("apple", "A12BADFE12345678", null)]
    [InlineData("qq", "../12345", null)]
    public void DirectPathValidatesCatalogIds(string platform, string id, string? expected) =>
        Assert.Equal(expected, AmllLyricsSource.DirectPath(Spotify with { Platform = platform, NativeId = id }));

    [Fact]
    public async Task ExactLookupUsesOneGetAndRetainsIdentity()
    {
        using var cache = new TemporaryCache();
        using var handler = new FixtureHandler((_, _) => Task.FromResult<string?>(Payload()));
        using var client = new HttpClient(handler);
        var source = new AmllLyricsSource(client, cache.Path);
        var candidate = await source.FetchAsync(Spotify, CancellationToken.None);
        Assert.NotNull(candidate);
        Assert.Equal(SpotifyId, candidate.Id);
        Assert.Equal(Isrc, candidate.Isrc);
        Assert.Equal("Request Album", candidate.Album);
        Assert.Equal("spotify", candidate.Platform);
        Assert.Equal("AMLL", LyricsSelection.Select([candidate], Spotify).Winner?.Provider);
        Assert.Equal("cdn.jsdelivr.net", Assert.Single(handler.Requests).Host);
        Assert.NotEqual(AmllLyricsSource.GetCachePath(), AmllLyricsSource.GetCachePath(preview: true));
    }

    [Theory]
    [InlineData("Wrong Artist", Isrc)]
    [InlineData("Artist", "USAAA2600002")]
    public async Task ExactPathCannotOverrideMetadataConflicts(string artist, string isrc)
    {
        using var cache = new TemporaryCache();
        using var client = new HttpClient(new FixtureHandler((uri, _) =>
            Task.FromResult<string?>(uri.AbsolutePath.EndsWith(".ttml", StringComparison.Ordinal) ? Payload(artist, isrc) : null)));
        Assert.Null(await new AmllLyricsSource(client, cache.Path).FetchAsync(Spotify, CancellationToken.None));
    }

    [Fact]
    public async Task ColdIndexIsSupplementalAndRecoversFrom404()
    {
        using var cache = new TemporaryCache();
        var releaseIndex = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handler = new FixtureHandler(async (uri, token) =>
        {
            if (uri.AbsolutePath.EndsWith(IndexPath, StringComparison.Ordinal))
            {
                await releaseIndex.Task.WaitAsync(token);
                return Index;
            }
            return uri.AbsolutePath.EndsWith("/raw-lyrics/match.ttml", StringComparison.Ordinal) ? Raw : null;
        });
        using var client = new HttpClient(handler);
        var source = new AmllLyricsSource(client, cache.Path);
        Assert.Null(await source.FetchAsync(Spotify, CancellationToken.None));
        Assert.Contains(handler.Requests, uri => uri.Host == "raw.githubusercontent.com" && uri.AbsolutePath.EndsWith(SpotifyId + ".ttml", StringComparison.Ordinal));
        releaseIndex.SetResult();

        var recovered = await PollCandidate(source, Spotify);
        Assert.NotNull(recovered);
        Assert.Equal("match.ttml", recovered.Id);
        Assert.Equal(Isrc, recovered.Isrc);
        Assert.Equal("AMLL", LyricsSelection.Select([recovered], Spotify).Winner?.Provider);
        Assert.Single(handler.Requests.Where(uri => uri.AbsolutePath.EndsWith(IndexPath, StringComparison.Ordinal)));
        Assert.DoesNotContain(handler.Requests, uri => uri.AbsolutePath.EndsWith("/raw-lyrics/wrong.ttml", StringComparison.Ordinal));

        var apple = Spotify with { Platform = "apple", NativeId = null, Isrc = null };
        var unbound = await source.FetchAsync(apple, CancellationToken.None);
        Assert.NotNull(unbound);
        Assert.Equal(LyricsEvidence.UserContribution, unbound.Evidence);
        Assert.Null(LyricsSelection.Select([unbound], apple).Winner);
        var peer = new LyricsCandidate("NetEase", "netease", "42", apple.Title, apple.Artist, apple.Album, 200,
            new(Times.Zip(Vocal, (time, text) => new LyricLine(time, text)).ToArray()), 100);
        Assert.Equal("AMLL", LyricsSelection.Select([peer, unbound], apple).Winner?.Provider);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(25, true)]
    public async Task DiskIndexExpiresAfter24Hours(int ageHours, bool refresh)
    {
        using var cache = new TemporaryCache();
        await File.WriteAllTextAsync(cache.Path, Index);
        File.SetLastWriteTimeUtc(cache.Path, DateTime.UtcNow.AddHours(-ageHours));
        using var handler = new FixtureHandler((uri, _) => Task.FromResult<string?>(
            uri.AbsolutePath.EndsWith(IndexPath, StringComparison.Ordinal) ? Index : Raw));
        using var client = new HttpClient(handler);
        var source = new AmllLyricsSource(client, cache.Path);
        var track = Spotify with { Platform = "apple", NativeId = null };
        Assert.NotNull(await PollCandidate(source, track));
        Assert.Equal(refresh, handler.Requests.Any(uri => uri.AbsolutePath.EndsWith(IndexPath, StringComparison.Ordinal)));
    }

    private static async Task<LyricsCandidate?> PollCandidate(AmllLyricsSource source, Track track)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var candidate = await source.FetchAsync(track, CancellationToken.None);
            if (candidate is not null) return candidate;
            await Task.Delay(20);
        }
        return null;
    }

    private sealed class TemporaryCache : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("notchmuse-amll-");
        public string Path => System.IO.Path.Combine(directory.FullName, "amll-index.jsonl");
        public void Dispose() => directory.Delete(recursive: true);
    }

    private sealed class FixtureHandler(Func<Uri, CancellationToken, Task<string?>> response) : HttpMessageHandler
    {
        public ConcurrentQueue<Uri> Requests { get; } = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            Requests.Enqueue(uri);
            var text = await response(uri, cancellationToken);
            return text is null ? new(HttpStatusCode.NotFound) : new(HttpStatusCode.OK) { Content = new StringContent(text) };
        }
    }
}
