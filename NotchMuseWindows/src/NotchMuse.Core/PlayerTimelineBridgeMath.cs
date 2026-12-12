using System.Globalization;

namespace NotchMuse.Core;

public static class PlayerTimelineBridgeMath
{
    public static double? ParseClockSeconds(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var parts = text.Trim().Replace('：', ':').Split(':');
        if (parts.Length is not (2 or 3) ||
            parts[^2].Length is < 1 or > 2 || parts[^1].Length != 2 ||
            (parts.Length == 3 && parts[1].Length != 2) ||
            parts.Any(part => !part.All(char.IsAsciiDigit)) ||
            !int.TryParse(parts[^2], NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) ||
            !int.TryParse(parts[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) ||
            minutes > 59 || seconds > 59)
        {
            return null;
        }

        var hours = 0;
        if (parts.Length == 3 &&
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out hours))
        {
            return null;
        }

        return hours * 3600.0 + minutes * 60 + seconds;
    }

    public static (double PositionSeconds, double DurationSeconds)? ExtractTimelineFromTexts(
        IEnumerable<string?> texts, double knownDurationSeconds = 0)
    {
        (double PositionSeconds, double DurationSeconds)? combined = null;
        var clocks = new List<double>();
        foreach (var text in texts)
        {
            if (text is null) continue;

            var separator = text.IndexOf('/');
            if (separator < 0)
            {
                if (ParseClockSeconds(text) is double clock)
                    clocks.Add(clock);
                continue;
            }

            if (Validate(ParseClockSeconds(text[..separator]), ParseClockSeconds(text[(separator + 1)..]))
                is not { } pair)
            {
                continue;
            }

            if (combined.HasValue && combined.Value != pair) return null;
            combined = pair;
        }

        if (combined.HasValue) return combined;
        return clocks.Count switch
        {
            2 => Validate(clocks[0], clocks[1]),
            1 when knownDurationSeconds > 15 => Validate(clocks[0], knownDurationSeconds),
            _ => null
        };
    }

    public static double? ConvertRangeToSeconds(
        double value, double minimum, double maximum, double knownDurationSeconds)
    {
        if (!double.IsFinite(value) || value < minimum || value > maximum)
            return null;

        return SecondsPerRangeUnit(minimum, maximum, knownDurationSeconds) is double scale
            ? value * scale
            : null;
    }

    public static double? ConvertSecondsToRangeValue(
        double targetSeconds, double minimum, double maximum, double durationSeconds)
    {
        if (!double.IsFinite(targetSeconds)) return null;

        return SecondsPerRangeUnit(minimum, maximum, durationSeconds) is double scale
            ? Math.Clamp(targetSeconds / scale, minimum, maximum)
            : null;
    }

    private static (double, double)? Validate(double? position, double? duration) =>
        position is >= 0 && duration is >= 15 and <= 7200 && position <= duration + 1
            ? (position.Value, duration.Value)
            : null;

    private static double? SecondsPerRangeUnit(double minimum, double maximum, double duration)
    {
        if (minimum != 0 || !double.IsFinite(maximum) || maximum <= minimum ||
            !double.IsFinite(duration))
        {
            return null;
        }

        var knownDuration = duration > 15;
        var tolerance = Math.Max(10, duration * 0.15);
        if (knownDuration ? Math.Abs(maximum - duration) <= tolerance : maximum is > 105 and <= 7200)
        {
            return 1;
        }

        if (knownDuration && (Near(maximum, 1) || Near(maximum, 100) || Near(maximum, 1000)))
            return duration / maximum;

        if (maximum > 15000 && (!knownDuration || Math.Abs(maximum / 1000 - duration) <= tolerance))
            return 0.001;

        return null;

        static bool Near(double value, double nominal) => Math.Abs(value - nominal) <= nominal * 0.01;
    }
}
