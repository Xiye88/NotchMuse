using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace NotchMuse.Core;

public static class PlayerLiveLyricFilter
{
    private static readonly char[] LineBreaks = ['\r', '\n'];

    private static readonly HashSet<string> ChromeLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "播放", "暂停", "上一首", "下一首", "词", "桌面歌词", "音质", "音效",
        "标准", "极高", "无损", "喜欢", "收藏", "推荐", "Chill 放松", "搜索",
        "Play", "Pause", "Next", "Previous", "Lyrics", "Quality", "Search",
        "NotchMuse", "汽水音乐", "网易云音乐", "QQ音乐", "QQ 音乐", "酷狗音乐",
        "Spotify", "Apple Music", "等待播放音乐…", "等待播放音乐...",
        "Waiting for music…", "Waiting for music...",
        "Start", "开始", "Task View", "任务视图", "Widgets", "小组件",
        "Chrome Legacy Window", "Chrome_WidgetWin_0", "Chrome_WidgetWin_1", "Chrome_RenderWidgetHostHWND",
        "Intermediate D3D Window", "DesktopWindowXamlSource", "Windows.UI.Core.CoreWindow",
        "ApplicationFrameWindow", "ApplicationFrameInputSinkWindow", "CefBrowserWindow",
        "WebView2", "EdgeWebView", "Electron", "System Tray", "Taskbar", "任务栏",
        "桌面歌词窗口", "迷你模式", "主窗口", "播放控制", "Running applications", "运行中的应用程序"
    };

    private static readonly Regex InternalWindowNamePattern = new(
        @"\A(?:Chrome(?:_WidgetWin_\d+|_RenderWidgetHostHWND|\s+Legacy\s+Window)"
        + @"|Intermediate\s+D3D\s+Window|DesktopWindowXamlSource|CefBrowserWindow"
        + @"|ApplicationFrame(?:InputSink)?Window|Windows\.UI\.(?:Core\.CoreWindow|Input\.InputSite))\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex NonLyricPattern = new(
        @"\A(?:\d{1,2}:\d{2}(?:\s*/\s*\d{1,2}:\d{2})?|[+\-−]?\d+(?:[.,]\d+)*\s*[%％]?)\z"
        + @"|\A(?:(?:Ctrl|Control|Alt|Shift|Win)\s*\+|v\d+(?:\.\d+)+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex TrailingTitleAnnotation = new(
        @"\s*(?:\([^()]+\)|（[^（）]+）)\s*\z",
        RegexOptions.CultureInvariant);

    public static bool IsPlayerProcessId(int pid, IReadOnlySet<uint> playerPids) =>
        pid > 0 && playerPids.Contains((uint)pid);

    public static string? SelectBestLine(
        IEnumerable<string?> rawTexts,
        string? trackTitle,
        string? trackArtist,
        string? playerLabel = null)
    {
        var normTitle = Normalize(trackTitle);
        var normArtist = Normalize(trackArtist);
        var titleArtist = normTitle + normArtist;
        var artistTitle = normArtist + normTitle;
        var label = TrimCandidate(playerLabel ?? "");
        string? firstWeakMatch = null;

        foreach (var rawText in rawTexts)
        {
            if (string.IsNullOrEmpty(rawText)) continue;

            foreach (var part in rawText.Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries))
            {
                var line = TrimCandidate(part);
                if (line.Length is < 2 or > 140 ||
                    ChromeLabels.Contains(line) ||
                    line.Equals(label, StringComparison.OrdinalIgnoreCase) ||
                    NonLyricPattern.IsMatch(line) ||
                    InternalWindowNamePattern.IsMatch(line))
                {
                    continue;
                }

                var normalized = Normalize(line);
                if (normalized.Length == 0 ||
                    normalized == normTitle ||
                    normalized == normArtist ||
                    normalized == titleArtist ||
                    normalized == artistTitle ||
                    IsSeparatedTrackIdentity(line, normTitle, normArtist, trackTitle))
                {
                    continue;
                }

                var hasLetter = false;
                var hasWhitespace = false;
                var asciiCount = 0;
                var nonAsciiCount = 0;
                foreach (var rune in line.EnumerateRunes())
                {
                    hasWhitespace |= Rune.IsWhiteSpace(rune);
                    hasLetter |= Rune.IsLetter(rune);
                    if (!Rune.IsLetterOrDigit(rune)) continue;

                    if (rune.IsAscii)
                        asciiCount++;
                    else
                        nonAsciiCount++;
                }

                if (!hasLetter) continue;
                if (hasWhitespace || nonAsciiCount >= 4 || asciiCount >= 6) return line;
                firstWeakMatch ??= line;
            }
        }

        return firstWeakMatch;
    }

    private static bool IsSeparatedTrackIdentity(
        string line, string normTitle, string normArtist, string? trackTitle)
    {
        if (normTitle.Length == 0 || normArtist.Length == 0) return false;

        // A player can include a translation in parentheses on only one surface.
        var baseTrackTitle = Normalize(TrailingTitleAnnotation.Replace(trackTitle ?? "", ""));

        for (var i = 1; i < line.Length - 1; i++)
        {
            if (line[i] is not ('-' or '–' or '—' or '－')) continue;

            var left = line[..i];
            var right = line[(i + 1)..];
            if ((Normalize(left) == normArtist && MatchesTitle(right)) ||
                (Normalize(right) == normArtist && MatchesTitle(left)))
            {
                return true;
            }
        }

        return false;

        bool MatchesTitle(string value)
        {
            var normalized = Normalize(value);
            if (normalized == normTitle) return true;

            var baseTitle = Normalize(TrailingTitleAnnotation.Replace(value, ""));
            return baseTrackTitle.Length > 0 && baseTitle == baseTrackTitle;
        }
    }

    private static string TrimCandidate(string value)
    {
        var start = 0;
        var end = value.Length;
        while (start < end && IsTrimCharacter(value[start])) start++;
        while (end > start && IsTrimCharacter(value[end - 1])) end--;
        return value[start..end];

        static bool IsTrimCharacter(char c) => char.IsWhiteSpace(c) || char.IsControl(c);
    }

    private static string Normalize(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";

        var result = new StringBuilder(value.Length);
        foreach (var rune in value.EnumerateRunes())
        {
            if (Rune.IsLetterOrDigit(rune))
                result.Append(Rune.ToLowerInvariant(rune).ToString());
        }

        return result.ToString();
    }
}
