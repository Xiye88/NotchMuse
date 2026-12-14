using NotchMuse.Core;
using Xunit;

namespace NotchMuse.Tests;

public sealed class PlayerLiveLyricFilterTests
{
    [Theory]
    [InlineData(100, true)]
    [InlineData(101, true)]
    [InlineData(200, false)]
    [InlineData(201, false)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void TaskbarTextRequiresAnExactPositivePlayerPid(int pid, bool expected) =>
        Assert.Equal(expected, PlayerLiveLyricFilter.IsPlayerProcessId(pid, new HashSet<uint> { 100, 101, 0, uint.MaxValue }));

    [Theory]
    [InlineData("Chrome Legacy Window")]
    [InlineData("Chrome_WidgetWin_0")]
    [InlineData("Chrome_WidgetWin_1")]
    [InlineData("chrome_widgetwin_37")]
    [InlineData("Chrome_RenderWidgetHostHWND")]
    [InlineData("Intermediate D3D Window")]
    [InlineData("INTERMEDIATE  D3D  WINDOW")]
    [InlineData("DesktopWindowXamlSource")]
    [InlineData("Windows.UI.Core.CoreWindow")]
    [InlineData("Windows.UI.Input.InputSite")]
    [InlineData("ApplicationFrameWindow")]
    [InlineData("ApplicationFrameInputSinkWindow")]
    [InlineData("CefBrowserWindow")]
    [InlineData("WebView2")]
    [InlineData("EdgeWebView")]
    [InlineData("Electron")]
    [InlineData("System Tray")]
    [InlineData("Taskbar")]
    [InlineData("任务栏")]
    [InlineData("桌面歌词窗口")]
    [InlineData("迷你模式")]
    [InlineData("主窗口")]
    [InlineData("播放控制")]
    [InlineData("Running applications")]
    [InlineData("运行中的应用程序")]
    public void SelectBestLine_RejectsInternalWindowNamesAndHostLabels(string label)
    {
        const string line = "晚风轻吹过";
        Assert.Null(PlayerLiveLyricFilter.SelectBestLine([label], null, null));
        Assert.Equal(line, PlayerLiveLyricFilter.SelectBestLine([label, line], null, null));
    }

    [Fact]
    public void SelectBestLine_SodaEmptyVoicemail_IgnoresTitleArtistEcho()
    {
        string?[] candidates =
        [
            "Empty Voicemail - 落日航线",
            "That I still hold close",
            "播放",
            "00:38 / 04:12"
        ];

        Assert.Equal("That I still hold close",
            PlayerLiveLyricFilter.SelectBestLine(candidates, "Empty Voicemail", "落日航线", "汽水音乐"));
    }

    [Theory]
    [InlineData("Love In The Details (爱在细节里)")]
    [InlineData("Love In The Details")]
    public void SelectBestLine_SodaLoveInTheDetails_IgnoresBilingualTitleArtistEcho(string trackTitle)
    {
        string?[] candidates =
        [
            "Love In The Details (爱在细节里) - 哇泽",
            "y you never ask me why",
            "下一首"
        ];

        Assert.Equal("y you never ask me why",
            PlayerLiveLyricFilter.SelectBestLine(candidates, trackTitle, "哇泽", "汽水音乐"));
    }

    [Fact]
    public void SelectBestLine_SodaColdPhoneLine_IgnoresBothSeparatorStyles()
    {
        string?[] candidates =
        [
            "Cold Phone Line - 落日航线",
            "Cold Phone Line-落日航线",
            "out on the table ooooh"
        ];

        Assert.Equal("out on the table ooooh",
            PlayerLiveLyricFilter.SelectBestLine(candidates, "Cold Phone Line", "落日航线", "汽水音乐"));
    }

    [Fact]
    public void SelectBestLine_NoLyricExists_ReturnsNull()
    {
        string?[] candidates =
        [
            null, "", " \t\0 ", "0:38", "00:38 / 04:12", "42", "100%",
            "落日航线", "Empty Voicemail", "落日航线 — Empty Voicemail",
            "Empty Voicemail落日航线", "播放", "下一首", "pLaY", "QQ 音乐",
            "Ctrl+Alt+L", "v0.9.12-beta", "♪ …", "custom player"
        ];

        Assert.Null(PlayerLiveLyricFilter.SelectBestLine(
            candidates, "Empty Voicemail", "落日航线", "Custom Player"));
    }

    [Fact]
    public void SelectBestLine_SplitsAndTrimsCandidates_PrefersFirstStrongLine()
    {
        string?[] candidates =
        [
            "Hi",
            "\0  Pause \r\n\t晚风轻吹过 \u0001 \rLonger lyric after the first strong line"
        ];

        Assert.Equal("晚风轻吹过",
            PlayerLiveLyricFilter.SelectBestLine(candidates, null, null));
    }
}
