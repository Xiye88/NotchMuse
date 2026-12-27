namespace NotchMuse.Core;

public static class KuGouTitleParser
{
    private const string Marker = "酷狗音乐";
    private static readonly string[] Separators = [" - ", " – ", " — "];

    public static (string Title, string Artist)? TryParse(string windowTitle)
    {
        if (string.IsNullOrWhiteSpace(windowTitle)) return null;
        var text = windowTitle;
        var index = text.IndexOf(Marker, StringComparison.Ordinal);
        if (index < 0)
        {
            for (var k = 1; k < Marker.Length; k++)
            {
                if (!text.StartsWith(Marker[k..], StringComparison.Ordinal) ||
                    !text.EndsWith(Marker[..k], StringComparison.Ordinal)) continue;
                text = Marker[..k] + text[..^k];
                index = 0;
                break;
            }
        }
        if (index >= 0)
        {
            var after = text[(index + Marker.Length)..].TrimStart();
            var before = text[..index].TrimEnd();
            if (after.Length >= 2 && IsDash(after[0]) && char.IsWhiteSpace(after[1]))
                after = after[1..].TrimStart();
            if (before.Length > 0 && IsDash(before[^1]) &&
                (before.Length == 1 || char.IsWhiteSpace(before[^2]) || before[^1] != '-'))
                before = before[..^1].TrimEnd();
            var space = after.Length > 0 && before.Length > 0 &&
                !char.IsWhiteSpace(after[^1]) && !char.IsWhiteSpace(before[0]) &&
                ((IsDash(before[0]) && before.Length > 1 && before[1] == ' ') || IsDash(after[^1]));
            if (before.StartsWith('(') && after.Length > 0 && !char.IsWhiteSpace(after[^1])) space = true;
            text = (after + (space ? " " : "") + before).Trim();
            if (text.Length >= 2 && IsDash(text[^1]) && text[^2] == ' ') text = text[..^2].TrimEnd();
        }

        var split = -1;
        foreach (var separator in Separators)
        {
            var position = text.IndexOf(separator, StringComparison.Ordinal);
            if (position >= 0 && (split < 0 || position < split)) split = position;
        }
        if (split < 0) return null;
        var artist = text[..split].Trim();
        var title = text[(split + 3)..].Trim();
        return artist.Length == 0 || title.Length == 0 || artist == "桌面歌词" ? null : (title, artist);
    }

    private static bool IsDash(char c) => c is '-' or '–' or '—';

    public static (double PositionSeconds, double DurationSeconds)? TryParseTimeRatio(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var parts = text.Split('/', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || parts.Any(p => p.Length is not (5 or 8) || p[2] != ':' ||
            (p.Length == 8 && p[5] != ':')) ||
            PlayerTimelineBridgeMath.ParseClockSeconds(parts[0]) is not double position ||
            PlayerTimelineBridgeMath.ParseClockSeconds(parts[1]) is not double duration ||
            duration is <= 10 or > 7200 || position > duration + 1) return null;
        return (position, duration);
    }
}
