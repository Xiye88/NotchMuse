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
        var raw = Regex.Replace(windowTitle, @"^[▶▸►▷⏸●•♪♫🎵🎶]+", "");

        if (process == "kugou")
            return ParseKugou(raw);

        var value = raw.Trim();
        if (value.Length == 0) return null;

        return process switch
        {
            "cloudmusic" => ParseNetEase(value),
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

    private static ParsedDesktopTrack? ParseKugou(string raw)
    {
        var value = UnscrollKugouTitle(raw);
        if (value is null || !HasSeparator(value))
            return null;

        value = Regex.Replace(value, @"^\s*酷狗音乐\s*[-–—]\s*", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"\s*[-–—]\s*酷狗音乐\s*$", "", RegexOptions.IgnoreCase).Trim();

        // Kugou PC formats window titles as "Artist - Title"
        var split = SplitLast(value);
        return split is null || VersionTag.IsMatch(split.Value.Second)
            ? null
            : new("kugou", split.Value.Second, split.Value.First);
    }

    private static string? UnscrollKugouTitle(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.Length == 0 || trimmed is "酷狗音乐" or "KuGou")
            return null;

        const string marker = "酷狗音乐";

        // Case 1: Full "酷狗音乐" marker appears inside the scrolled title
        var markerStart = raw.IndexOf(marker, StringComparison.Ordinal);
        if (markerStart >= 0)
        {
            var markerEnd = markerStart + marker.Length;
            var after = raw[markerEnd..].TrimStart(' ', '-', '–', '—');
            var before = raw[..markerStart].TrimEnd(' ', '-', '–', '—');
            var circular = (after + before).Trim(' ', '-', '–', '—');
            if (HasSeparator(circular) && !circular.Contains(marker, StringComparison.Ordinal))
                return circular;
        }

        // Case 2: "酷狗音乐" itself is split across the wrap seam (e.g. "音乐 BEYOND - Amani - 酷狗")
        for (var k = 1; k < marker.Length; k++)
        {
            var tail = marker[..k];
            var head = marker[k..];
            if (trimmed.EndsWith(tail, StringComparison.Ordinal) && trimmed.StartsWith(head, StringComparison.Ordinal))
            {
                var middle = trimmed[head.Length..^tail.Length].Trim(' ', '-', '–', '—');
                if (HasSeparator(middle) && !middle.Contains(marker, StringComparison.Ordinal))
                    return middle;
            }
        }

        var fallback = trimmed;
        fallback = Regex.Replace(fallback, @"^\s*酷狗音乐\s*[-–—]\s*", "", RegexOptions.IgnoreCase);
        fallback = Regex.Replace(fallback, @"\s*[-–—]\s*酷狗音乐\s*$", "", RegexOptions.IgnoreCase);
        return fallback.Trim();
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
        var matches = Regex.Matches(value, @"\s+[-–—]\s+");
        if (matches.Count == 0) return null;

        var separator = matches[^1];
        var first = value[..separator.Index].Trim();
        var second = value[(separator.Index + separator.Length)..].Trim();
        return first.Length == 0 || second.Length == 0 ? null : (first, second);
    }
}
