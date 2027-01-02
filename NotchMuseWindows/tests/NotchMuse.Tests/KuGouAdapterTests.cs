using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text;
using NotchMuse.Core;
using NotchMuse.Sources;
using Xunit;

namespace NotchMuse.Tests;

public sealed class AppLanguageDefaultsTests
{
    [Theory]
    [InlineData("zh-CN", false)]
    [InlineData("zh-TW", false)]
    [InlineData("en-US", true)]
    [InlineData("ja-JP", true)]
    public void DefaultEnglishLanguageUsesUiCulture(string cultureName, bool expected)
    {
        var uiCulture = CultureInfo.GetCultureInfo(cultureName);
        Assert.Equal(expected, AppLanguageDefaults.DefaultEnglishLanguage(uiCulture));
    }
}

public sealed class KuGouAdapterTests
{
    [Theory]
    [InlineData("天快乐 - 酷狗音乐 陈奕迅 - 阴")]
    [InlineData("音乐 陈奕迅 - 阴天快乐 - 酷狗")]
    [InlineData("陈奕迅 - 阴天快乐 - 酷狗音乐")]
    [InlineData("阴天快乐 - 酷狗音乐 陈奕迅 - ")]
    public void Title(string text) =>
        Assert.Equal(("阴天快乐", "陈奕迅"), KuGouTitleParser.TryParse(text));

    [Fact]
    public void EveryRotation()
    {
        foreach (var dash in new[] { "-", "–", "—" })
        {
            var value = $"TFBOYS {dash} 样 (YOUNG) {dash} 酷狗音乐 ";
            for (var i = 0; i < value.Length; i++)
            {
                var rotated = value[i..] + value[..i];
                Assert.Equal(("样 (YOUNG)", "TFBOYS"), KuGouTitleParser.TryParse(rotated));
                Assert.Equal(("样 (YOUNG)", "TFBOYS"), KuGouTitleParser.TryParse(rotated.Trim()));
            }
        }
        foreach (var name in new[] { "", "酷狗音乐", "KuGou", "桌面歌词 - 酷狗音乐", "游戏专区",
            "信息", "歌单信息", "消息中心", "传歌到设备", "手机传歌", "歌手 - ", " - 歌名" })
            Assert.Null(KuGouTitleParser.TryParse(name));
    }

    [Fact]
    public void Timeline()
    {
        Assert.Equal((250d, 264d), KuGouTitleParser.TryParseTimeRatio("04:10/04:24"));
        Assert.Equal((3723d, 3900d), KuGouTitleParser.TryParseTimeRatio("01:02:03 / 01:05:00"));
        Assert.Equal((7201d, 7200d), KuGouTitleParser.TryParseTimeRatio("02:00:01/02:00:00"));
        foreach (var bad in new[] { "", "0", "00:01/00:10", "-1:00/01:00", "00:60/02:00",
            "00:00/02:00:01", "04:26/04:24", "01:00/02:00/03:00", "ab:cd/02:00" })
            Assert.Null(KuGouTitleParser.TryParseTimeRatio(bad));
    }

    private static byte[] Encode(string raw)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionMode.Compress, true)) zlib.Write(Encoding.UTF8.GetBytes(raw));
        byte[] key = [0x40, 0x47, 0x61, 0x77, 0x5e, 0x32, 0x74, 0x47, 0x51, 0x36, 0x31, 0x2d, 0xce, 0xd2, 0x6e, 0x69];
        var bytes = output.ToArray(); for (var i = 0; i < bytes.Length; i++) bytes[i] ^= key[i % key.Length];
        return "krc1"u8.ToArray().Concat(bytes).ToArray();
    }

    [Fact]
    public void ChineseIniAndInvalidFiles()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var temp = Directory.CreateTempSubdirectory("歌词");
        try
        {
            var ini = Path.Combine(temp.FullName, "kugou.ini");
            File.WriteAllText(ini, $"LyricPath={temp.FullName}", Encoding.GetEncoding(936));
            var file = Path.Combine(temp.FullName, "陈奕迅 - 阴天快乐.krc");
            var cache = new KuGouLocalLyricCache(ini);
            var song = new Track("阴天快乐", "陈奕迅", "", 264, Platform: "kugou");
            File.WriteAllBytes(file, "krc1bad"u8.ToArray());
            Assert.NotNull(cache.LatestModificationUtc);
            Assert.Null(cache.Find(song));
            File.WriteAllBytes(file, new byte[2 * 1024 * 1024 + 1]);
            Assert.Null(cache.LatestModificationUtc);
            Assert.Null(cache.Find(song));
        }
        finally { temp.Delete(true); }
    }

    [Fact]
    public async Task LocalHitPrecedesNetwork()
    {
        var temp = Directory.CreateTempSubdirectory("酷狗测试");
        try
        {
            var ini = Path.Combine(temp.FullName, "kugou.ini");
            File.WriteAllText(ini, $"[config]\r\nLyricPath={temp.FullName}{Path.DirectorySeparatorChar}\r\n");
            var cache = new KuGouLocalLyricCache(ini);
            var song = new Track("样 (YOUNG)", "TFBOYS", "", 264, Platform: "kugou");
            var body = string.Join("\n", Enumerable.Range(0, 24).Select(i =>
                $"[{i * 11000},3000]<0,1000,0>测试<1000,2000,0>第{i}行"));
            var raw = "[total:264123]\n" + body;
            var bytes = Encode(raw);
            Assert.Equal(raw, KugouSource.DecodeKrcBytes(bytes));
            Assert.Equal(raw, KugouSource.DecodeKrcBytes(Encoding.UTF8.GetBytes(raw)));
            Assert.Null(cache.LatestModificationUtc);
            var file = Path.Combine(temp.FullName, "TFBOYS - 样 (YOUNG)-c178a134be08ab688d2199d75368a931-329920069-00000000.krc");
            File.WriteAllBytes(file, bytes);
            Assert.NotNull(cache.LatestModificationUtc);
            var damaged = Path.Combine(temp.FullName, "TFBOYS - 样 (YOUNG).krc");
            File.WriteAllBytes(damaged, "broken"u8.ToArray());
            File.SetLastWriteTimeUtc(damaged, DateTime.UtcNow.AddMinutes(1));
            Assert.NotNull(cache.Find(song with { Duration = 0 }));
            Assert.Null(cache.Find(song with { Duration = 270 }));
            Assert.Null(cache.Find(song with { Artist = "Other" }));
            Assert.Null(cache.Find(song with { Platform = "spotify" }));
            Assert.Null(cache.Find(song with { Title = "样 (Live)" }));
            var hit = Assert.IsType<LyricsCandidate>(cache.Find(song));
            Assert.Equal(264.123, hit.Duration, 3);
            Assert.Equal(2, hit.Document.Lines[0].Words!.Count);
            using var handler = new NoNetwork();
            using var client = new HttpClient(handler);
            var source = new KugouSource(client, cache);
            Assert.True((await source.FetchAsync(song, default))?.LiveIdentityVerified);
            var result = await LyricsEngine.Create(client, kuGouCache: cache).FindAsync(song, default);
            Assert.Equal("Kugou", result.Decision.Winner?.Provider);
            Assert.Equal(0, Assert.Single(result.Sources).ElapsedMs);
            Assert.Equal(0, handler.Requests);
            File.Delete(file);
            File.Delete(damaged);
            File.WriteAllText(Path.Combine(temp.FullName, "TFBOYS - 样 (YOUNG).krc"), body);
            Assert.Equal(256d, cache.Find(song with { Duration = 0 })?.Duration);
        }
        finally { temp.Delete(true); }
    }

    [Fact]
    public void LocalCacheMatchesCollaboratingArtistsAndReadsHashAndTotal()
    {
        var temp = Directory.CreateTempSubdirectory("酷狗测试");
        try
        {
            var cache = new KuGouLocalLyricCache(lyricDirectories: [temp.FullName]);
            var track = new Track("Something Just Like This", "The Chainsmokers, Coldplay", "", 0, Platform: "kugou");
            var file = Path.Combine(temp.FullName,
                "The Chainsmokers、Coldplay - Something Just Like This-681810a732dfcd3c11363b1cd8235a73-388259468-00000000.krc");
            var body = string.Join("\n", Enumerable.Range(0, 24).Select(i =>
                $"[{i * 11000},3000]<0,1000,0>测试<1000,2000,0>第{i}行"));
            File.WriteAllBytes(file, Encode("[total:264123]\n" + body));

            var hit = Assert.IsType<LyricsCandidate>(cache.Find(track));

        Assert.Equal("681810a732dfcd3c11363b1cd8235a73", hit.Id);
        Assert.Equal(264.123d, hit.Duration);
        }
        finally { temp.Delete(true); }
    }

    [Fact]
    public void ParseTolerantJsonHandlesDuplicateKeys()
    {
        var root = Assert.IsType<System.Text.Json.Nodes.JsonObject>(
            HttpLyricsSource.ParseTolerantJson("""{"name":"a","name":"b","nested":{"k":1,"k":2}}"""));

        Assert.Equal("b", root["name"]?.GetValue<string>());
        var nested = Assert.IsType<System.Text.Json.Nodes.JsonObject>(root["nested"]);
        Assert.Equal(2, nested["k"]?.GetValue<int>());
    }

    [Fact]
    public void PlayerCatalogAllowsPearDesktopAndZenYouTubeMusic()
    {
        const string title = "Example Song - YouTube Music";

        Assert.True(PlayerCatalog.Allows("pear-desktop", title, "auto"));
        Assert.True(PlayerCatalog.Allows("zen.exe", title, "auto"));
        Assert.False(PlayerCatalog.IsBrowser("citizen.exe"));
    }

    private sealed class NoNetwork : HttpMessageHandler
    {
        public int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Requests);
            throw new InvalidOperationException("Unexpected network request");
        }
    }
}
