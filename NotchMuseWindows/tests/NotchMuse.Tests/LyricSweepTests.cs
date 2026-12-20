using NotchMuse.Core;
using Xunit;

namespace NotchMuse.Tests;

public sealed class LyricSweepTests
{
    [Fact]
    public void SixSecondWordAccumulatesSubThresholdFramesBetweenDraws()
    {
        var sweep = new SweepRedrawState();
        LyricLine[] lines = [new(0, "A long phrase", 7, [new(0, 6, "A"), new(6, 7, " long phrase")])];
        var lastDraw = 0;
        var redraws = 0;
        for (var frame = 0; frame <= 360; frame++)
        {
            var moment = Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, frame / 60d));
            if (!sweep.Update(moment.Progress)) continue;
            Assert.InRange(frame - lastDraw, 0, 3);
            lastDraw = frame;
            redraws++;
            sweep.MarkDrawn();
        }
        Assert.InRange(redraws, 120, 181);
        Assert.InRange(sweep.DisplayedProgress, .076, .078);
    }

    [Fact]
    public void ShortWordJumpCatchesUpAndBackwardSeekResetsImmediately()
    {
        var sweep = new SweepRedrawState();
        Assert.True(sweep.Update(0.1, reset: true));
        sweep.MarkDrawn();
        Assert.True(sweep.Update(0.7));
        Assert.InRange(sweep.DisplayedProgress, .29, .31);
        for (var frame = 0; frame < 20; frame++) sweep.Update(.7);
        Assert.Equal(.7, sweep.DisplayedProgress);
        Assert.True(sweep.Update(.05));
        Assert.Equal(.05, sweep.DisplayedProgress);
        Assert.True(sweep.Update(0, reset: true));
        Assert.Equal(0, sweep.DisplayedProgress);
    }

    [Fact]
    public void EvaluateReturnsNullDuringIntro()
    {
        LyricLine[] lines = [new(5, "First lyric")];

        Assert.Null(LyricTimelineEvaluator.Evaluate(lines, 4.99));
        Assert.Equal(0, Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, 5)).LineIndex);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void EvaluateRejectsNonFiniteTime(double time)
    {
        Assert.Null(LyricTimelineEvaluator.Evaluate([new LyricLine(0, "Lyric")], time));
    }

    [Fact]
    public void EvaluateReturnsNullForEmptyTimeline()
    {
        Assert.Null(LyricTimelineEvaluator.Evaluate([], 0));
    }

    [Fact]
    public void OverlappingLinesUseTheLastStartedPrimaryAndItsOwnWords()
    {
        LyricLine[] lines =
        [
            new(1, "Singer A", End: 10, Translation: "First translation"),
            new(3, "Singer B", End: 8, Words: [new(3, 5, "Singer "), new(5, 7, "B")],
                Translation: "Second translation")
        ];

        var moment = Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, 4));

        Assert.Equal(1, moment.LineIndex);
        Assert.Equal("Singer B", moment.Text);
        Assert.Equal("Second translation", moment.Translation);
        Assert.Equal(new LyricHighlight("", "Singer ", 0.5), moment.Highlight);
        Assert.Equal(0.4375, moment.Progress);
        Assert.Equal(moment with { Translation = null }, LyricTimelineEvaluator.Evaluate(
            [lines[0], lines[1] with { Translation = null }], 4));
    }

    [Fact]
    public void EqualStartsUseTheLastLine()
    {
        LyricLine[] lines = [new(3, "First"), new(3, "Second")];

        var moment = Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, 3));

        Assert.Equal(1, moment.LineIndex);
        Assert.Equal("Second", moment.Text);
    }

    [Theory]
    [InlineData(10, "", "We ", 0, 0)]
    [InlineData(11, "", "We ", 0.5, 0.1875)]
    [InlineData(12, "We ", "We sing!", 0, 0.375)]
    [InlineData(13, "We ", "We sing!", 0.5, 0.6875)]
    [InlineData(14, "We sing!", "We sing!", 1, 1)]
    public void WordTimingReturnsExactPrefixesAndCharacterProgress(
        double time, string before, string through, double fraction, double progress)
    {
        LyricLine[] lines = [new(10, "We sing!", Words: [new(10, 12, "We "), new(12, 14, "sing!")])];

        var moment = Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, time));

        Assert.Equal(new LyricHighlight(before, through, fraction), moment.Highlight);
        Assert.Equal(progress, moment.Progress);
        Assert.False(moment.IsEstimated);
    }

    [Fact]
    public void ZeroDurationWordContributesItsTextToTheNextValidPrefix()
    {
        LyricLine[] lines = [new(1, "AB", Words: [new(2, 2, "A"), new(2, 4, "B")])];

        var moment = Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, 1.5));

        Assert.Equal(new LyricHighlight("A", "AB", 0), moment.Highlight);
        Assert.Equal(0.5, moment.Progress);
    }

    [Fact]
    public void ExplicitLineEndUsesItsOwnDuration()
    {
        LyricLine[] lines = [new(10, "Timed", End: 14), new(40, "Next")];

        var moment = Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, 12));

        Assert.Equal(0.5, moment.Progress);
        Assert.Null(moment.Highlight);
        Assert.False(moment.IsEstimated);
    }

    [Fact]
    public void PlainLrcSweepCompletesBeforeALongInstrumentalGapEnds()
    {
        LyricLine[] lines = [new(10, "This line is long enough to hit the eight-second cap"), new(40, "Next")];

        var halfway = Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, 14));
        var complete = Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, 18));

        Assert.Equal(0.5, halfway.Progress);
        Assert.Equal(1, complete.Progress);
        Assert.Equal(0, complete.LineIndex);
        Assert.Null(halfway.Highlight);
        Assert.True(halfway.IsEstimated);
    }

    [Fact]
    public void EstimatedDurationIsLimitedByTheNextLineStart()
    {
        LyricLine[] lines = [new(10, "Hold this line"), new(11, "Next")];

        var moment = Assert.IsType<LyricMoment>(LyricTimelineEvaluator.Evaluate(lines, 10.5));

        Assert.Equal(0.5, moment.Progress);
        Assert.True(moment.IsEstimated);
    }

    [Theory]
    [InlineData(0.25, 50, 0)]
    [InlineData(0.75, 100, 50)]
    public void FallbackProgressFillsWrappedRowsInOrder(double progress, double firstWidth, double secondWidth)
    {
        VisualLineSpan[] lines = [new(10, 0, 100, 20, 0, 5), new(15, 20, 100, 20, 5, 5)];

        var rects = LyricSweepGeometryMath.ComputeLineClipRects(lines, null, progress);

        Assert.Collection(rects,
            rect => Assert.Equal(new SweepClipRect(10, 0, firstWidth, 20), rect),
            rect => Assert.Equal(new SweepClipRect(15, 20, secondWidth, 20), rect));
    }

    [Fact]
    public void WordHighlightUsesMeasuredPrefixWidthsOnTheActiveRow()
    {
        VisualLineSpan[] lines =
        [
            new(10, 0, 100, 20, 0, 5),
            new(20, 20, 80, 20, 5, 5),
            new(15, 40, 90, 20, 10, 5)
        ];
        var highlight = new LyricHighlight("ABCDEf", "ABCDEfghi", 0.5);

        var rects = LyricSweepGeometryMath.ComputeLineClipRects(lines, highlight, 0,
            (start, length) =>
            {
                Assert.Equal(5, start);
                return length switch
                {
                    1 => 10,
                    4 => 66,
                    _ => throw new System.ArgumentOutOfRangeException(nameof(length))
                };
            });

        Assert.Collection(rects,
            rect => Assert.Equal(new SweepClipRect(10, 0, 100, 20), rect),
            rect => Assert.Equal(new SweepClipRect(20, 20, 38, 20), rect),
            rect => Assert.Equal(new SweepClipRect(15, 40, 0, 20), rect));
    }

    [Theory]
    [InlineData(0.25, 50, 0)]
    [InlineData(0.75, 100, 50)]
    public void WordCrossingAWrapFinishesTheFirstRowBeforeLightingTheSecond(
        double fraction, double firstWidth, double secondWidth)
    {
        VisualLineSpan[] lines = [new(0, 0, 100, 20, 0, 5), new(0, 20, 100, 20, 5, 5)];
        var highlight = new LyricHighlight("", "abcdefghij", fraction);

        var rects = LyricSweepGeometryMath.ComputeLineClipRects(lines, highlight, 0);

        Assert.Collection(rects,
            rect => Assert.Equal(firstWidth, rect.Width),
            rect => Assert.Equal(secondWidth, rect.Width));
    }

    [Fact]
    public void EmptyLayoutProducesNoRects()
    {
        Assert.Empty(LyricSweepGeometryMath.ComputeLineClipRects([], null, 0.5));
        Assert.Empty(LyricSweepGeometryMath.ComputeLineClipRects(
            [new VisualLineSpan(0, 0, 0, 20, 0, 0)], null, 0.5));
    }
}
