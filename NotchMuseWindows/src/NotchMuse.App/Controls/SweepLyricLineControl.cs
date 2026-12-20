using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.TextFormatting;
using NotchMuse.Core;

namespace NotchMuse.App.Controls;

/// <summary>
/// Centered lyric row with per-visual-line glyph-clipped reading-order sweep
/// and silky opacity + subtle vertical glide transitions — ZERO abrupt font-size scaling jump!
/// </summary>
public sealed class SweepLyricLineControl : Border
{
    private readonly Grid sweepHost = new();
    private readonly TextBlock basePrimary = new();
    private readonly TextBlock sweepPrimary = new();
    private readonly GeometryGroup sweepClip = new() { FillRule = FillRule.Nonzero };
    private readonly TextBlock translationBlock = new();
    private readonly Border timePill = new();
    private readonly TextBlock timeText = new();
    private readonly TranslateTransform glideTransform = new();

    private LyricHighlight? currentHighlight;
    private readonly SweepRedrawState sweep = new();
    private int distanceFromActive = 99;
    private double baseFontSize = 22;
    private bool wasActive;

    public double StartTime { get; }
    public string PrimaryText { get; }
    public string? TranslationText { get; }

    public event Action<double>? SeekRequested;

    public SweepLyricLineControl(double startTime, string primaryText, string? translationText, bool showBilingual)
    {
        StartTime = startTime;
        PrimaryText = string.IsNullOrWhiteSpace(primaryText) ? "♪" : primaryText;
        TranslationText = translationText;

        CornerRadius = new CornerRadius(12);
        // Constant uniform padding prevents any layout-reflow vertical jump on line transitions!
        Padding = new Thickness(24, 12, 24, 12);
        Margin = new Thickness(12, 3, 12, 3);
        Background = System.Windows.Media.Brushes.Transparent;
        Cursor = System.Windows.Input.Cursors.Hand;
        RenderTransform = glideTransform;

        var root = new Grid();
        var textStack = new StackPanel
        {
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(34, 0, 34, 0)
        };

        basePrimary.Text = PrimaryText;
        basePrimary.TextAlignment = TextAlignment.Center;
        basePrimary.TextWrapping = TextWrapping.Wrap;
        basePrimary.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");

        sweepPrimary.Text = PrimaryText;
        sweepPrimary.TextAlignment = TextAlignment.Center;
        sweepPrimary.TextWrapping = TextWrapping.Wrap;
        sweepPrimary.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
        sweepPrimary.Clip = sweepClip;
        sweepPrimary.Visibility = Visibility.Collapsed;

        sweepHost.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
        sweepHost.Children.Add(basePrimary);
        sweepHost.Children.Add(sweepPrimary);
        sweepHost.SizeChanged += (_, _) => UpdateClipGeometry();
        textStack.Children.Add(sweepHost);

        translationBlock.Text = translationText ?? "";
        translationBlock.TextAlignment = TextAlignment.Center;
        translationBlock.TextWrapping = TextWrapping.Wrap;
        translationBlock.Margin = new Thickness(0, 5, 0, 0);
        translationBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
        SetShowBilingual(showBilingual);
        textStack.Children.Add(translationBlock);

        // Hover MM:SS Timestamp Pill on the right
        timeText.Text = FormatTimestamp(startTime);
        timeText.FontSize = 10.5;
        timeText.FontWeight = FontWeights.Medium;
        timeText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");

        timePill.CornerRadius = new CornerRadius(6);
        timePill.Padding = new Thickness(7, 2.5, 7, 2.5);
        timePill.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
        timePill.VerticalAlignment = VerticalAlignment.Center;
        timePill.SetResourceReference(Border.BackgroundProperty, "ControlBrush");
        timePill.Child = timeText;
        timePill.Opacity = 0;
        timePill.IsHitTestVisible = false;

        root.Children.Add(textStack);
        root.Children.Add(timePill);
        Child = root;

        MouseEnter += (_, _) =>
        {
            SetResourceReference(Border.BackgroundProperty, "HoverRowBrush");
            timePill.Opacity = 1;
        };
        MouseLeave += (_, _) =>
        {
            Background = System.Windows.Media.Brushes.Transparent;
            timePill.Opacity = 0;
        };
        MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            SeekRequested?.Invoke(StartTime);
        };

        ApplyVisualState(99, 0, 22, null, 1.0, animate: false);
    }

    public void SetShowBilingual(bool showBilingual)
    {
        translationBlock.Visibility = showBilingual && !string.IsNullOrWhiteSpace(TranslationText)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    public void ApplyVisualState(
        int distance, double progress, double activeFontSize,
        System.Windows.Media.Brush? customAccentBrush, double lyricOpacity,
        bool animate = true, LyricHighlight? highlight = null)
    {
        distanceFromActive = distance;
        sweep.Update(distance == 0 ? progress : 0, reset: true);
        currentHighlight = distance == 0 ? highlight : null;
        if (distance != 0) sweepClip.Children.Clear();
        baseFontSize = Math.Clamp(activeFontSize, 14, 34);

        var isActive = distance == 0;
        var stablePrimarySize = Math.Max(15, baseFontSize * 0.92);
        var stableSubSize = Math.Max(11.5, stablePrimarySize * 0.62);
        var weight = isActive ? FontWeights.Bold : FontWeights.Medium;

        basePrimary.FontSize = stablePrimarySize;
        basePrimary.FontWeight = weight;
        sweepPrimary.FontSize = stablePrimarySize;
        sweepPrimary.FontWeight = weight;
        translationBlock.FontSize = stableSubSize;

        var duration = TimeSpan.FromMilliseconds(220);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        if (isActive)
        {
            sweepPrimary.Visibility = Visibility.Visible;
            if (customAccentBrush is not null)
                sweepPrimary.Foreground = customAccentBrush;
            else
                sweepPrimary.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");

            var glowColor = customAccentBrush switch
            {
                SolidColorBrush scb => System.Windows.Media.Color.FromArgb(62, scb.Color.R, scb.Color.G, scb.Color.B),
                LinearGradientBrush lgb when lgb.GradientStops.Count > 0 =>
                    System.Windows.Media.Color.FromArgb(62, lgb.GradientStops[0].Color.R, lgb.GradientStops[0].Color.G, lgb.GradientStops[0].Color.B),
                _ => System.Windows.Media.Color.FromArgb(62, 224, 109, 27)
            };
            sweepPrimary.Effect = new DropShadowEffect
            {
                Color = glowColor,
                BlurRadius = 10,
                ShadowDepth = 0,
                Opacity = 0.42
            };

            AnimateOpacity(basePrimary, 0.36 * lyricOpacity, animate, duration, ease);
            AnimateOpacity(sweepPrimary, lyricOpacity, animate, duration, ease);
            AnimateOpacity(translationBlock, 0.86 * lyricOpacity, animate, duration, ease);

            if (animate && !wasActive)
            {
                glideTransform.BeginAnimation(
                    TranslateTransform.YProperty,
                    new DoubleAnimation(3.5, 0, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
            }
        }
        else
        {
            var fade = distance switch
            {
                1 => 0.56,
                2 => 0.36,
                3 => 0.25,
                _ => 0.18
            };
            sweepPrimary.Visibility = Visibility.Collapsed;
            sweepPrimary.Effect = null;

            AnimateOpacity(basePrimary, fade * lyricOpacity, animate, duration, ease);
            AnimateOpacity(translationBlock, fade * 0.78 * lyricOpacity, animate, duration, ease);
        }

        if (!animate)
        {
            glideTransform.BeginAnimation(TranslateTransform.YProperty, null);
            glideTransform.Y = 0;
        }

        wasActive = isActive;
        UpdateClipGeometry();
    }

    private static void AnimateOpacity(UIElement target, double to, bool animate, TimeSpan duration, IEasingFunction ease)
    {
        if (animate)
        {
            target.BeginAnimation(OpacityProperty, new DoubleAnimation(to, duration) { EasingFunction = ease });
        }
        else
        {
            target.BeginAnimation(OpacityProperty, null);
            target.Opacity = to;
        }
    }

    public void UpdateSweepProgress(double progress, LyricHighlight? highlight = null)
    {
        if (distanceFromActive != 0) return;
        var redraw = sweep.Update(progress, reduceMotion: !SystemParameters.ClientAreaAnimation);
        var renderedHighlight = sweep.Interpolate(highlight, PrimaryText);
        var wordChanged = renderedHighlight?.PrefixBefore != currentHighlight?.PrefixBefore ||
            renderedHighlight?.PrefixThrough != currentHighlight?.PrefixThrough;
        currentHighlight = renderedHighlight;
        if (redraw || wordChanged) UpdateClipGeometry();
    }

    private void UpdateClipGeometry()
    {
        if (distanceFromActive != 0) return;

        var width = sweepHost.ActualWidth;
        var desiredWidth = sweepHost.DesiredSize.Width;
        var maxWidth = Math.Max(40, width > 0 ? width : 520);
        var paragraphWidth = width > 0 ? width : desiredWidth > 0 ? desiredWidth : maxWidth;

        IReadOnlyList<SweepClipRect> rects;
        try
        {
            rects = FormatClipRects(paragraphWidth);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            rects = width <= 0
                ? [new SweepClipRect(0, 0, desiredWidth * sweep.DisplayedProgress, sweepHost.DesiredSize.Height)]
                : [];
        }

        sweepClip.Children.Clear();
        for (var i = 0; i < rects.Count; i++)
        {
            var rect = rects[i];
            if (rect.Width > 0.05 && rect.Height > 0)
            {
                var topPad = i == 0 ? 2.0 : 0.0;
                var bottomPad = i == rects.Count - 1 ? 2.0 : 0.0;
                sweepClip.Children.Add(
                    new RectangleGeometry(new Rect(rect.X, rect.Y - topPad, rect.Width, rect.Height + topPad + bottomPad)));
            }
        }

        if (sweepClip.Children.Count == 0)
            sweepClip.Children.Add(new RectangleGeometry(new Rect(0, 0, 0, 0)));
        sweep.MarkDrawn();
    }

    private IReadOnlyList<SweepClipRect> FormatClipRects(double paragraphWidth)
    {
        var text = basePrimary.Text;
        if (string.IsNullOrEmpty(text)) return [];

        var typeface = new Typeface(
            basePrimary.FontFamily, basePrimary.FontStyle, basePrimary.FontWeight, basePrimary.FontStretch);
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var culture = basePrimary.Language.GetSpecificCulture();
        var runProperties = new LyricRunProperties(typeface, basePrimary.FontSize, culture)
        {
            PixelsPerDip = pixelsPerDip
        };
        var source = new LyricTextSource(text, runProperties) { PixelsPerDip = pixelsPerDip };
        var paragraph = new LyricParagraphProperties(runProperties, basePrimary.FlowDirection);

        using var formatter = TextFormatter.Create(TextOptions.GetTextFormattingMode(basePrimary));
        var spans = new List<VisualLineSpan>();
        var formattedLines = new Dictionary<int, TextLine>();
        TextLineBreak? previousBreak = null;
        try
        {
            var start = 0;
            var y = 0.0;
            while (start < text.Length)
            {
                var line = formatter.FormatLine(source, start, paragraphWidth, paragraph, previousBreak);
                formattedLines.Add(start, line);
                previousBreak?.Dispose();
                previousBreak = null;

                // The final formatter line can include a synthetic end-of-paragraph character.
                var length = Math.Min(line.Length, text.Length - start);
                if (length <= 0) break;

                spans.Add(new VisualLineSpan(line.Start, y, line.Width, line.Height, start, length));
                y += line.Height;
                start += length;
                if (start < text.Length)
                    previousBreak = line.GetTextLineBreak();
            }

            return LyricSweepGeometryMath.ComputeLineClipRects(
                spans, currentHighlight, sweep.DisplayedProgress, MeasurePrefixWidth);
        }
        finally
        {
            previousBreak?.Dispose();
            foreach (var line in formattedLines.Values)
                line.Dispose();
        }

        double MeasurePrefixWidth(int start, int length)
        {
            var line = formattedLines[start];
            var lineLength = Math.Min(line.Length, text.Length - start);
            if (length == lineLength) return line.Width;

            try
            {
                var bounds = line.GetTextBounds(start, length);
                if (bounds is { Count: > 0 })
                {
                    var width = 0.0;
                    foreach (var bound in bounds)
                        width += bound.Rectangle.Width;

                    if (double.IsFinite(width)) return width;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                // Preserve the formatted row when its prefix bounds are unavailable.
            }

            return line.Width * length / lineLength;
        }
    }

    private sealed class LyricTextSource(string text, TextRunProperties properties) : TextSource
    {
        public override TextRun GetTextRun(int textSourceCharacterIndex) =>
            textSourceCharacterIndex < text.Length
                ? new TextCharacters(text, textSourceCharacterIndex, text.Length - textSourceCharacterIndex, properties)
                : new TextEndOfParagraph(1);

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(
            int textSourceCharacterIndexLimit)
        {
            var length = Math.Clamp(textSourceCharacterIndexLimit, 0, text.Length);
            var range = length > 0 ? new CharacterBufferRange(text, 0, length) : default;
            return new TextSpan<CultureSpecificCharacterBufferRange>(
                length, new CultureSpecificCharacterBufferRange(properties.CultureInfo, range));
        }

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(
            int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    private sealed class LyricRunProperties(Typeface typeface, double fontSize, CultureInfo culture)
        : TextRunProperties
    {
        public override Typeface Typeface => typeface;
        public override double FontRenderingEmSize => fontSize;
        public override double FontHintingEmSize => fontSize;
        public override TextDecorationCollection? TextDecorations => null;
        public override System.Windows.Media.Brush ForegroundBrush => System.Windows.Media.Brushes.Black;
        public override System.Windows.Media.Brush? BackgroundBrush => null;
        public override CultureInfo CultureInfo => culture;
        public override TextEffectCollection? TextEffects => null;
    }

    private sealed class LyricParagraphProperties(
        TextRunProperties properties, System.Windows.FlowDirection flowDirection) : TextParagraphProperties
    {
        public override System.Windows.FlowDirection FlowDirection => flowDirection;
        public override TextAlignment TextAlignment => TextAlignment.Center;
        public override double LineHeight => 0;
        public override bool FirstLineInParagraph => false;
        public override TextRunProperties DefaultTextRunProperties => properties;
        public override TextWrapping TextWrapping => TextWrapping.Wrap;
        public override TextMarkerProperties? TextMarkerProperties => null;
        public override double Indent => 0;
    }

    private static string FormatTimestamp(double seconds)
    {
        var clamped = Math.Max(0, seconds);
        var ts = TimeSpan.FromSeconds(clamped);
        return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", (int)ts.TotalMinutes, ts.Seconds);
    }
}
