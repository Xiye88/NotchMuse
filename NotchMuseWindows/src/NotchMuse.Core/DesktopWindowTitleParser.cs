using System.Text.RegularExpressions;

namespace NotchMuse.Core;

public sealed record ParsedDesktopTrack(string Platform, string Title, string Artist);

public static class DesktopWindowTitleParser
{
    private static readonly Regex VersionTag = new(
        @"^(?:Live|Remix|Remaster(?:ed)?|伴奏|纯音乐|完整版|.*版)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static ParsedDesktopTrack? TryParse(string processName, string windowTitle)
    {
        var process = Path.GetFileNameWithoutExtension(processName).Trim().ToLowerInvariant();
        var value = Regex.Replace(windowTitle.Trim(), @"^[▶▸►▷⏸●•♪♫🎵🎶\s]+", "").Trim();
        if (value.Length == 0) return null;

        return process switch
        {
            "cloudmusic" => ParseNetEase(value),
            "kugou" => ParseKugou(value),
            "qqmusic" => ParseQq(value),
            "kwmusic" => ParseKuwo(value),
            _ => null
        };
    }

    private static ParsedDesktopTrack? ParseNetEase(string value)
    {
        if (value is "网易云音乐" or "CloudMusic" or "迷你播放器" or "桌面歌词" || !HasSeparator(value))
            return null;

        value = Regex.Replace(value, @"\s*[-–—]\s*网易云音乐\s*$", "").Trim();
        var split = SplitLast(value);
        return split is null || VersionTag.IsMatch(split.Value.Second)
            ? null
            : new("netease", split.Value.First, split.Value.Second);
    }

    private static ParsedDesktopTrack? ParseKugou(string value)
    {
        if (value is "酷狗音乐" or "KuGou" || !HasSeparator(value))
            return null;

        value = Regex.Replace(value, @"^酷狗音乐\s*[-–—]\s*", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"\s*[-–—]\s*酷狗音乐\s*$", "", RegexOptions.IgnoreCase).Trim();

        // Kugou PC formats window titles as "Artist - Title"
        var split = SplitLast(value);
        return split is null || VersionTag.IsMatch(split.Value.Second)
            ? null
            : new("kugou", split.Value.Second, split.Value.First);
    }

    private static ParsedDesktopTrack? ParseQq(string value)
    {
        if (value is "QQ音乐" or "QQMusic" || !HasSeparator(value))
            return null;

        value = Regex.Replace(value, @"^\s*QQ音乐\s*[-–—]\s*", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"\s*[-–—]\s*QQ音乐\s*$", "", RegexOptions.IgnoreCase).Trim();

        var split = SplitLast(value);
        return split is null || VersionTag.IsMatch(split.Value.Second)
            ? null
            : new("qq", split.Value.First, split.Value.Second);
    }

    private static ParsedDesktopTrack? ParseKuwo(string value)
    {
        if (value is "酷我音乐" || !HasSeparator(value))
            return null;

        value = Regex.Replace(value, @"^\s*酷我音乐\s*[-–—]\s*", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"\s*[-–—]\s*酷我音乐\s*$", "", RegexOptions.IgnoreCase).Trim();

        var split = SplitLast(value);
        return split is null || VersionTag.IsMatch(split.Value.Second)
            ? null
            : new("kuwo", split.Value.First, split.Value.Second);
    }

    private static bool HasSeparator(string value) =>
        Regex.IsMatch(value, @"\s+[-–—]\s+");

    private static (string First, string Second)? SplitLast(string value)
    {
        var match = Regex.Match(value, @"^(.+)\s+[-–—]\s+(.+?)$");
        if (!match.Success) return null;

        var first = match.Groups[1].Value.Trim();
        var second = match.Groups[2].Value.Trim();
        return first.Length == 0 || second.Length == 0 ? null : (first, second);
    }
}
