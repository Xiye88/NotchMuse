using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using NotchMuse.App.Themes;
using NotchMuse.Core;
using NotchMuse.Sources;

namespace NotchMuse.App;

public partial class LyricRematchWindow : Window
{
    private sealed record CandidateRow(LyricsCandidate Candidate, string Title, string Details);

    private readonly Track track;
    private readonly LyricsEngine engine;
    private readonly LyricsCandidate? original;
    private readonly LyricsCandidate? savedCandidate;
    private readonly bool english;
    private readonly double originalOffset;
    private readonly Action<double> previewOffset;
    private readonly Func<ManualLyricOverride?, bool> save;
    private readonly LyricsCorrectionSync corrections;
    private readonly IReadOnlyList<SourceResult> autoSources;
    private CancellationTokenSource? searchCts, loadCts;
    private LyricsCandidate? selected;
    private IReadOnlyList<LyricLine> previewLines = [];
    private double offset;
    private bool ended, settingRows, userClearedShare;

    public LyricRematchWindow(Track track, LyricsEngine engine, LyricsCandidate? original, ManualLyricOverride? saved,
        bool english, Action<double> previewOffset, Func<ManualLyricOverride?, bool> save,
        LyricsCorrectionSync corrections, IReadOnlyList<SourceResult> autoSources)
    {
        this.track = track;
        this.engine = engine;
        this.original = original;
        savedCandidate = saved?.Candidate;
        this.english = english;
        this.previewOffset = previewOffset;
        this.save = save;
        this.corrections = corrections;
        this.autoSources = autoSources;
        originalOffset = offset = saved?.OffsetSeconds ?? 0;
        InitializeComponent();
        Title = Local("Manual Match", "手动匹配歌词");
        SongLabel.Content = Local("Song", "歌名");
        ArtistLabel.Content = Local("Artist", "歌手");
        SearchButton.Content = Local("Search", "搜索");
        RetryButton.Content = Local("Retry automatic", "自动重试");
        OffsetLabel.Text = Local("Track offset", "单曲偏移");
        OffsetHint.Text = Local("+ earlier · − later", "正值提前 · 负值延后");
        ResetOffsetButton.Content = Local("Reset offset", "重置偏移");
        ShareCorrectionBox.Content = Local("Share this correction to improve lyric matching", "分享本次修正，帮助改进歌词匹配");
        ShareCorrectionBox.IsChecked = true;
        ShareCorrectionBox.Click += (_, _) => userClearedShare = ShareCorrectionBox.IsChecked != true;
        ImportButton.Content = Local("Import LRC", "导入 LRC");
        RestoreButton.Content = Local("Restore automatic match", "恢复自动匹配");
        CancelButton.Content = Local("Cancel", "取消");
        CandidateList.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, Local("Candidates", "候选歌词"));
        PreviewList.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, Local("Lyrics preview", "歌词预览"));
        SongInput.Text = track.Title;
        ArtistInput.Text = track.Artist;
        SetRows(original is null ? [] : [original]);
        ShowPreview(original, 0);
        UpdateActions();
        PreviewKeyDown += (_, args) =>
        {
            if (args.Key != System.Windows.Input.Key.Escape) return;
            args.Handled = true;
            Close();
        };
        SourceInitialized += (_, _) => ThemeManager.ApplyWindowChrome(this, ThemeManager.IsDarkActive);
        Loaded += async (_, _) =>
        {
            if (original is null) await SearchAsync(automatic: false);
        };
        Closed += (_, _) =>
        {
            ended = true;
            searchCts?.Cancel();
            loadCts?.Cancel();
        };
    }

    private string Local(string en, string zh) => english ? en : zh;

    private void SetRows(IEnumerable<LyricsCandidate> candidates)
    {
        settingRows = true;
        CandidateList.ItemsSource = candidates.Select(candidate =>
        {
            var precision = candidate.Document.Lines.Count == 0 ? Local("Preview to check timing", "预览后确认精度") :
                candidate.Evidence == LyricsEvidence.PlainLyrics ? Local("Plain text", "纯文本") :
                candidate.Document.Lines.Any(line => line.Words is { Count: > 0 }) ? Local("Word timed", "逐字") : Local("Line timed", "逐行");
            var time = candidate.Duration is > 0 and <= 86400
                ? TimeSpan.FromSeconds(candidate.Duration).ToString(@"m\:ss", CultureInfo.InvariantCulture) : "—";
            var title = string.IsNullOrWhiteSpace(candidate.Artist) ? candidate.Title : $"{candidate.Title} — {candidate.Artist}";
            return new CandidateRow(candidate, title,
                $"{MainWindow.FormatProviderLabel(candidate.Provider, english)} · {precision} · {time}");
        }).ToArray();
        settingRows = false;
    }

    private async void OnSearch(object sender, RoutedEventArgs e) => await SearchAsync(automatic: false);
    private async void OnRetry(object sender, RoutedEventArgs e) => await SearchAsync(automatic: true);

    private async Task SearchAsync(bool automatic)
    {
        if (!automatic && string.IsNullOrWhiteSpace(SongInput.Text)) return;
        searchCts?.Cancel();
        loadCts?.Cancel();
        using var request = new CancellationTokenSource();
        searchCts = request;
        selected = null;
        SetRows([]);
        ShowPreview(original, 0);
        UpdateActions();
        SearchStatus.Text = automatic ? Local("Retrying automatic match…", "正在自动重试…") : Local("Searching providers…", "正在搜索各歌词源…");
        try
        {
            IReadOnlyList<LyricsCandidate> rows;
            if (automatic)
            {
                var result = await engine.FindAsync(track, request.Token, force: true, automaticOnly: true);
                rows = result.Decision.Winner is { } winner ? [winner] : [];
            }
            else rows = await engine.SearchManualCandidatesAsync(SongInput.Text, ArtistInput.Text, track, request.Token);

            if (ended || request.IsCancellationRequested) return;
            SetRows(rows);
            SearchStatus.Text = rows.Count == 0 ? Local("No lyrics found", "未找到候选歌词")
                : $"{rows.Count} {Local("candidates", "个候选")}";
            if (automatic && rows.Count > 0) CandidateList.SelectedIndex = 0;
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(searchCts, request)) searchCts = null;
        }
    }

    private async void OnCandidateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (settingRows || CandidateList.SelectedItem is not CandidateRow row) return;
        loadCts?.Cancel();
        using var request = new CancellationTokenSource();
        loadCts = request;
        selected = null;
        ShowPreview(null, 0);
        UpdateActions();
        SearchStatus.Text = Local("Loading lyrics…", "正在加载歌词…");
        try
        {
            var loaded = await engine.LoadManualCandidateAsync(row.Candidate, request.Token);
            if (ended || request.IsCancellationRequested) return;
            selected = loaded;
            ShowPreview(loaded, 0);
            SearchStatus.Text = loaded is null ? Local("Lyrics unavailable for this candidate", "这个候选暂无可预览的歌词")
                : loaded.Document.Lines.Any(line => line.Words is { Count: > 0 }) ? Local("Word timed", "逐字歌词")
                : loaded.Evidence == LyricsEvidence.PlainLyrics ? Local("Plain text", "纯文本") : Local("Line timed", "逐行歌词");
            UpdateActions();
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(loadCts, request)) loadCts = null;
        }
    }

    private void ShowPreview(LyricsCandidate? candidate, double position)
    {
        previewLines = candidate?.Document.Normalized ?? [];
        PreviewList.ItemsSource = previewLines;
        UpdatePlayback(position);
    }

    internal void UpdatePlayback(double positionWithGlobalOffset)
    {
        var line = LyricTimelineEvaluator.Evaluate(previewLines, positionWithGlobalOffset + offset)?.LineIndex ?? -1;
        if (PreviewList.SelectedIndex == line) return;
        PreviewList.SelectedIndex = line;
        if (line >= 0) PreviewList.ScrollIntoView(previewLines[line]);
    }

    private void UpdateActions()
    {
        OffsetValue.Text = offset.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "s";
        ApplyButton.IsEnabled = selected is not null || offset != originalOffset;
        ApplyButton.Content = selected is null ? Local("Save offset", "保存偏移") : Local("Apply selected lyrics", "应用所选歌词");
        ShareCorrectionBox.IsEnabled = selected is not null && LyricsCorrectionSync.CanShare(track, selected);
        ShareCorrectionBox.IsChecked = !userClearedShare && (selected is null || ShareCorrectionBox.IsEnabled);
    }

    private void SetOffset(double value)
    {
        offset = Math.Round(Math.Clamp(value, -10, 10), 1);
        InteractionSoundEngine.Play(InteractionSoundCue.Step);
        previewOffset(offset);
        UpdateActions();
    }

    private void OnOffsetStep(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: string amount } &&
            double.TryParse(amount, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
            SetOffset(offset + seconds);
    }

    private void OnResetOffset(object sender, RoutedEventArgs e) => SetOffset(0);

    private void OnImport(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "LRC (*.lrc)|*.lrc", CheckFileExists = true };
        if (dialog.ShowDialog(this) != true || ended) return;
        try
        {
            using var input = File.OpenRead(dialog.FileName);
            if (input.Length > 2 * 1024 * 1024) throw new InvalidDataException();
            using var reader = new StreamReader(input);
            var document = LyricParser.Parse(reader.ReadToEnd());
            if (document.Lines.Count == 0) throw new InvalidDataException();
            searchCts?.Cancel();
            loadCts?.Cancel();
            selected = new("Local LRC", "local", null, track.Title, track.Artist, track.Album, track.Duration, document);
            SetRows([selected]);
            ShowPreview(selected, 0);
            SearchStatus.Text = Local("Imported LRC", "已导入 LRC");
            UpdateActions();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            SearchStatus.Text = Local("Could not read a timed LRC file", "无法读取带时间轴的 LRC 文件");
        }
    }

    private void OnRestore(object sender, RoutedEventArgs e) => Commit(null, share: false);
    private void OnCancel(object sender, RoutedEventArgs e) => Close();
    private void OnApply(object sender, RoutedEventArgs e) =>
        Commit(new(selected ?? savedCandidate, offset), ShareCorrectionBox.IsEnabled && ShareCorrectionBox.IsChecked == true);

    private void Commit(ManualLyricOverride? value, bool share)
    {
        try
        {
            if (!save(value))
            {
                Close();
                return;
            }
            if (share && selected is { } chosen)
                _ = corrections.ShareAsync(true, track, chosen, SongInput.Text, ArtistInput.Text, autoSources);
            Close();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            SearchStatus.Text = Local("Could not save the correction", "无法保存本次修正");
        }
    }
}
