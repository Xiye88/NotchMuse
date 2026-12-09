using System;
using System.Collections.Generic;
using System.Linq;

namespace NotchMuse.Core;

public sealed record LyricHighlight(string PrefixBefore, string PrefixThrough, double Fraction);

public sealed record LyricMoment(
    int LineIndex, string Text, string? Translation, double Progress,
    LyricHighlight? Highlight, bool IsEstimated);

public readonly record struct VisualLineSpan(
    double X, double Y, double Width, double Height, int StartChar, int Length);

public readonly record struct SweepClipRect(double X, double Y, double Width, double Height);

public static class LyricTimelineEvaluator
{
    public static LyricMoment? Evaluate(IReadOnlyList<LyricLine> lines, double timeSeconds)
    {
        if (lines.Count == 0 || !double.IsFinite(timeSeconds) || timeSeconds < lines[0].Start)
            return null;

        var low = 0;
        var high = lines.Count - 1;
        var index = -1;
        while (low <= high)
        {
            var mid = low + (high - low) / 2;
            if (lines[mid].Start <= timeSeconds)
            {
                index = mid;
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        if (index < 0) return null;

        var line = lines[index];
        if (line.Words is { Count: > 0 } words)
        {
            var prefix = "";
            foreach (var word in words)
            {
                var through = prefix + word.Text;
                if (word.End > word.Start && timeSeconds < word.End)
                {
                    var fraction = Math.Clamp((timeSeconds - word.Start) / (word.End - word.Start), 0, 1);
                    var highlight = new LyricHighlight(prefix, through, fraction);
                    var coveredChars = prefix.Length + (through.Length - prefix.Length) * fraction;
                    var progress = line.Text.Length > 0
                        ? Math.Clamp(coveredChars / line.Text.Length, 0, 1)
                        : 0;
                    return new LyricMoment(index, line.Text, line.Translation, progress, highlight, false);
                }

                prefix = through;
            }

            return new LyricMoment(
                index, line.Text, line.Translation, 1,
                new LyricHighlight(line.Text, line.Text, 1), false);
        }

        if (line.End is { } end && double.IsFinite(end) && end > line.Start + 0.05)
        {
            var progress = Math.Clamp((timeSeconds - line.Start) / (end - line.Start), 0, 1);
            return new LyricMoment(index, line.Text, line.Translation, progress, null, false);
        }

        var nextGap = index + 1 < lines.Count
            ? Math.Max(0.5, lines[index + 1].Start - line.Start)
            : double.PositiveInfinity;
        var estDuration = Math.Min(nextGap, Math.Clamp(line.Text.Trim().Length * 0.28 + 1.2, 2.0, 8.0));
        var estimatedProgress = Math.Clamp((timeSeconds - line.Start) / estDuration, 0, 1);
        return new LyricMoment(index, line.Text, line.Translation, estimatedProgress, null, true);
    }
}

public static class LyricSweepGeometryMath
{
    public static IReadOnlyList<SweepClipRect> ComputeLineClipRects(
        IReadOnlyList<VisualLineSpan> visualLines,
        LyricHighlight? highlight,
        double fallbackProgress,
        Func<int, int, double>? measurePrefixWidthInLine = null)
    {
        if (visualLines.Count == 0) return [];

        if (highlight is null)
        {
            var totalWidth = visualLines.Sum(line => Math.Max(0, line.Width));
            if (totalWidth <= 0) return [];

            var remaining = Math.Clamp(fallbackProgress, 0, 1) * totalWidth;
            var fallbackRects = new SweepClipRect[visualLines.Count];
            for (var i = 0; i < visualLines.Count; i++)
            {
                var line = visualLines[i];
                var width = Math.Min(Math.Max(0, line.Width), remaining);
                remaining = Math.Max(0, remaining - width);
                fallbackRects[i] = new SweepClipRect(line.X, line.Y, width, line.Height);
            }

            return fallbackRects;
        }

        var beforeLen = highlight.PrefixBefore.Length;
        var throughLen = highlight.PrefixThrough.Length;
        var fraction = Math.Clamp(highlight.Fraction, 0, 1);
        var rects = new SweepClipRect[visualLines.Count];
        var activeWidths = new double[visualLines.Count];
        var totalActiveWidth = 0.0;

        for (var i = 0; i < visualLines.Count; i++)
        {
            var line = visualLines[i];
            var width = Math.Max(0, line.Width);
            var lineEnd = line.StartChar + line.Length;
            var beforeWidth = 0.0;
            var throughWidth = 0.0;

            if (throughLen > line.StartChar && line.Length > 0)
            {
                if (beforeLen >= lineEnd)
                {
                    beforeWidth = throughWidth = width;
                }
                else
                {
                    var completedLen = Math.Clamp(beforeLen - line.StartChar, 0, line.Length);
                    var activeEndLen = Math.Clamp(throughLen - line.StartChar, 0, line.Length);
                    beforeWidth = MeasurePrefix(completedLen);
                    throughWidth = MeasurePrefix(activeEndLen);
                    if (throughLen > lineEnd)
                        throughWidth = width;
                }
            }

            rects[i] = new SweepClipRect(line.X, line.Y, beforeWidth, line.Height);
            activeWidths[i] = Math.Max(0, throughWidth - beforeWidth);
            totalActiveWidth += activeWidths[i];

            double MeasurePrefix(int length)
            {
                if (length == 0) return 0;
                var measured = measurePrefixWidthInLine?.Invoke(line.StartChar, length)
                    ?? width * length / line.Length;
                return Math.Clamp(measured, 0, width);
            }
        }

        // A word can straddle a wrap. Spend its elapsed width on the earlier row first.
        var remainingActiveWidth = totalActiveWidth * fraction;
        for (var i = 0; i < rects.Length; i++)
        {
            var addedWidth = Math.Min(activeWidths[i], remainingActiveWidth);
            var width = Math.Clamp(rects[i].Width + addedWidth, 0, Math.Max(0, visualLines[i].Width));
            rects[i] = rects[i] with { Width = width };
            remainingActiveWidth = Math.Max(0, remainingActiveWidth - addedWidth);
        }

        return rects;
    }
}
