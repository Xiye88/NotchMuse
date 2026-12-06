using System.IO;
using System.Runtime.InteropServices;
using NotchMuse.Core;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace NotchMuse.Platform;

public sealed record PlaybackSnapshot(
    string AppId,
    Track Track,
    bool Playing,
    double Position,
    DateTimeOffset CapturedAt,
    double Rate,
    byte[]? ArtworkBytes = null,
    bool IsEstimatedTimeline = false,
    string SourceKind = "smtc",
    string TimelineMode = "smtc_live",
    double RawRate = 1.0);

public sealed class SmtcService : IDisposable
{
    private const int MaxArtworkCacheEntries = 3;
    private const uint MaxArtworkBytes = 2 * 1024 * 1024;

    private GlobalSystemMediaTransportControlsSessionManager? manager;
    private GlobalSystemMediaTransportControlsSession? active;
    private readonly HashSet<GlobalSystemMediaTransportControlsSession> observed = [];
    private readonly Dictionary<string, byte[]?> artworkCache = new(StringComparer.Ordinal);
    private readonly Queue<string> artworkOrder = new();
    private readonly DesktopWindowFallbackProbe fallback = new();
    private readonly PlaybackTimelineTracker timelineTracker = new();
    private readonly object playbackLock = new();
    private PlaybackSnapshot? smtcSnapshot;
    private PlaybackSnapshot? desktopSnapshot;
    private long seekGeneration;
    private Timer? fallbackTimer;
    private int fallbackBusy;
    private long generation;
    private volatile bool disposed;
    private string lastRawState = "none";

    public string Selection { get; private set; } = "auto";
    public PlaybackSnapshot? Current { get; private set; }
    public event Action<PlaybackSnapshot?>? Changed;
    public event Action<string>? Error;

    public async Task StartAsync()
    {
        manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        manager.SessionsChanged += SessionsChanged;
        manager.CurrentSessionChanged += CurrentSessionChanged;
        fallbackTimer = new Timer(FallbackTick, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        RefreshSessions();
        await RefreshAsync();
    }

    public async Task SelectAsync(string selection)
    {
        lock (playbackLock)
        {
            Selection = selection;
            desktopSnapshot = null;
        }
        await RefreshAsync();
        FallbackTick(null);
    }

    private void RefreshSessions()
    {
        if (manager is null)
            return;

        var sessions = manager.GetSessions().ToHashSet();
        foreach (var old in observed.Where(s => !sessions.Contains(s)).ToArray())
        {
            Unsubscribe(old);
            observed.Remove(old);
        }

        foreach (var session in sessions.Where(s => !observed.Contains(s)))
        {
            observed.Add(session);
            session.MediaPropertiesChanged += MediaChanged;
            session.PlaybackInfoChanged += PlaybackChanged;
            session.TimelinePropertiesChanged += TimelineChanged;
        }
    }

    private async void SessionsChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        SessionsChangedEventArgs args)
    {
        RefreshSessions();
        await SafeRefresh();
    }

    private async void CurrentSessionChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        CurrentSessionChangedEventArgs args) => await SafeRefresh();

    private async void MediaChanged(
        GlobalSystemMediaTransportControlsSession sender,
        MediaPropertiesChangedEventArgs args) => await SafeRefresh();

    private async void PlaybackChanged(
        GlobalSystemMediaTransportControlsSession sender,
        PlaybackInfoChangedEventArgs args) => await SafeRefresh();

    private async void TimelineChanged(
        GlobalSystemMediaTransportControlsSession sender,
        TimelinePropertiesChangedEventArgs args) => await SafeRefresh();

    private void FallbackTick(object? state)
    {
        if (disposed || Interlocked.Exchange(ref fallbackBusy, 1) == 1)
            return;

        _ = SafeFallbackRefreshAsync();
    }

    private async Task SafeFallbackRefreshAsync()
    {
        try
        {
            if (Current is { SourceKind: "smtc", Playing: true } playing)
            {
                bool checkForFreeze;
                lock (playbackLock)
                    checkForFreeze = !timelineTracker.IsFrozenTimeline && timelineTracker.LastRawPosition <= 1.0 &&
                        (DateTimeOffset.UtcNow - playing.CapturedAt).TotalSeconds >= 1.0 &&
                        (DateTimeOffset.UtcNow - timelineTracker.TrackObservedAt).TotalSeconds >= 2.5;
                if (checkForFreeze) await SafeRefresh();
                return;
            }

            var selection = Selection;
            var snapshot = await Task.Run(() => fallback.Probe(selection));
            lock (playbackLock)
            {
                if (disposed || selection != Selection || smtcSnapshot?.Playing == true) return;
                if (snapshot is not null && desktopSnapshot is { } previous &&
                    snapshot.CapturedAt < previous.CapturedAt) return;
                desktopSnapshot = ToPlaybackSnapshot(snapshot, selection);
                PublishPreferred();
            }
        }
        catch (Exception e) when (e is InvalidOperationException or COMException)
        {
            Error?.Invoke(e.Message);
        }
        finally
        {
            Interlocked.Exchange(ref fallbackBusy, 0);
        }
    }

    private static PlaybackSnapshot? ToPlaybackSnapshot(DesktopFallbackSnapshot? snapshot, string selection)
    {
        if (snapshot is null) return null;
        var estimated = !snapshot.HasRealTimeline;
        var track = MediaMetadataSanitizer.Clean(new Track(
            snapshot.Title, snapshot.Artist, "", snapshot.Duration,
            Platform: snapshot.Platform, EstimatedTimeline: estimated), selection == "all");

        return string.IsNullOrWhiteSpace(track.Title) ? null : new PlaybackSnapshot(
            snapshot.ProcessName, track, snapshot.IsPlaying, snapshot.Position, snapshot.CapturedAt, 1,
            IsEstimatedTimeline: estimated, SourceKind: "fallback",
            TimelineMode: estimated ? "desktop_est" : "desktop_uia");
    }

    // Called under playbackLock so SMTC events, desktop samples and seeks share the same arbitration.
    private void PublishPreferred(bool force = false)
    {
        var next = smtcSnapshot?.Playing == true ? smtcSnapshot
            : desktopSnapshot?.Playing == true ? desktopSnapshot
            : smtcSnapshot ?? desktopSnapshot;
        var previous = Current;
        Current = next;
        if (next is null)
        {
            if (previous is not null) Changed?.Invoke(null);
        }
        else if (force || next.SourceKind == "smtc" || previous is null ||
            previous.SourceKind != next.SourceKind || previous.AppId != next.AppId ||
            previous.Playing != next.Playing || previous.TimelineMode != next.TimelineMode ||
            previous.Track != next.Track || Math.Abs(previous.Position - next.Position) > 1.5 ||
            Math.Abs(ProjectPosition(previous, next.CapturedAt) - next.Position) > 1.2)
        {
            Changed?.Invoke(next);
        }
    }

    private static double ProjectPosition(PlaybackSnapshot snapshot, DateTimeOffset now)
    {
        var position = snapshot.Position +
            (snapshot.Playing ? Math.Max(0, (now - snapshot.CapturedAt).TotalSeconds) * snapshot.Rate : 0);
        return snapshot.Track.Duration > 0 ? Math.Min(position, snapshot.Track.Duration) : position;
    }

    private async Task SafeRefresh()
    {
        try
        {
            await RefreshAsync();
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            Error?.Invoke(e.Message);
        }
    }

    private async Task RefreshAsync()
    {
        if (manager is null || disposed)
            return;

        var request = Interlocked.Increment(ref generation);
        var preferred = manager.GetCurrentSession();
        var ordered = manager.GetSessions()
            .OrderByDescending(s =>
                s.GetPlaybackInfo().PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
            .ThenByDescending(s => s == preferred)
            .ToArray();

        foreach (var session in ordered)
        {
            if (PlayerCatalog.IsBlacklisted(session.SourceAppUserModelId))
                continue;

            var props = await session.TryGetMediaPropertiesAsync();
            if (request != Interlocked.Read(ref generation) || disposed)
                return;

            lastRawState =
                $"AppId={session.SourceAppUserModelId} Title={props.Title} Artist={props.Artist}";

            if (!PlayerCatalog.Allows(
                    session.SourceAppUserModelId,
                    props.Title,
                    props.Artist,
                    Selection))
                continue;

            var timeline = session.GetTimelineProperties();
            var playback = session.GetPlaybackInfo();
            var profile = PlayerCatalog.Identify(session.SourceAppUserModelId);
            var track = MediaMetadataSanitizer.Clean(new Track(
                props.Title,
                props.Artist,
                props.AlbumTitle,
                (timeline.EndTime - timeline.StartTime).TotalSeconds,
                Platform: profile?.Id ?? "unknown"), Selection == "all");

            if (string.IsNullOrWhiteSpace(track.Title))
                continue;

            var cacheKey =
                $"{session.SourceAppUserModelId}|{track.Title}|{track.Artist}|{track.Album}";
            var artwork = await ReadArtworkCachedAsync(cacheKey, props.Thumbnail);
            if (request != Interlocked.Read(ref generation) || disposed)
                return;

            lock (playbackLock)
            {
                if (request != Interlocked.Read(ref generation) || disposed) return;

                var now = DateTimeOffset.UtcNow;
                var playing = playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                var rawPosition = (timeline.Position - timeline.StartTime).TotalSeconds;
                timelineTracker.ObserveSmtc(cacheKey, playing, rawPosition, track.Duration,
                    playback.PlaybackRate, timeline.LastUpdatedTime, now);
                var estimated = timelineTracker.IsFrozenTimeline;
                active = session;
                if (playing) desktopSnapshot = null;
                smtcSnapshot = new PlaybackSnapshot(
                    session.SourceAppUserModelId,
                    track with { EstimatedTimeline = estimated },
                    playing,
                    timelineTracker.CurrentPosition(now, track.Duration),
                    now,
                    timelineTracker.Rate,
                    artwork,
                    estimated,
                    TimelineMode: timelineTracker.TimelineMode,
                    RawRate: playback.PlaybackRate ?? 1.0);
                PublishPreferred();
            }

            if (playback.PlaybackStatus != GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) FallbackTick(null);
            return;
        }

        lock (playbackLock)
        {
            if (request != Interlocked.Read(ref generation) || disposed) return;
            active = null;
            smtcSnapshot = null;
            PublishPreferred();
        }
        FallbackTick(null);
    }

    private async Task<byte[]?> ReadArtworkCachedAsync(
        string key,
        IRandomAccessStreamReference? thumbnail)
    {
        if (artworkCache.TryGetValue(key, out var hit))
            return hit;

        byte[]? bytes = null;
        if (thumbnail is not null)
        {
            try
            {
                using var stream = await thumbnail.OpenReadAsync();
                if (stream is not null && stream.Size > 0 && stream.Size <= MaxArtworkBytes)
                {
                    var size = checked((uint)stream.Size);
                    using var reader = new DataReader(stream.GetInputStreamAt(0));
                    await reader.LoadAsync(size);
                    var buffer = new byte[checked((int)size)];
                    reader.ReadBytes(buffer);
                    bytes = buffer;
                }
            }
            catch (Exception e) when (
                e is COMException or InvalidOperationException or IOException)
            {
                bytes = null;
            }
        }

        if (artworkCache.Count >= MaxArtworkCacheEntries && artworkOrder.Count > 0)
        {
            var oldest = artworkOrder.Dequeue();
            artworkCache.Remove(oldest);
        }

        artworkCache[key] = bytes;
        artworkOrder.Enqueue(key);
        return bytes;
    }

    public void ApplyLocalSeek(double seconds, double duration)
    {
        lock (playbackLock)
        {
            Interlocked.Increment(ref seekGeneration);
            ApplyLocalSeekCore(seconds, duration);
        }
    }

    private void ApplyLocalSeekCore(double seconds, double duration)
    {
        if (Current is not { } current || !double.IsFinite(seconds)) return;

        var now = DateTimeOffset.UtcNow;
        var target = double.IsFinite(duration) && duration > 0
            ? Math.Clamp(seconds, 0, duration) : Math.Max(0, seconds);
        if (current.SourceKind == "smtc")
        {
            timelineTracker.ApplyUserSeek(target, duration, now, keepLocalOverride: true);
            smtcSnapshot = current with
            {
                Position = timelineTracker.AnchorPosition,
                CapturedAt = now,
                TimelineMode = timelineTracker.TimelineMode
            };
        }
        else
        {
            fallback.ApplyLocalSeek(target);
            desktopSnapshot = current with { Position = target, CapturedAt = now };
        }

        PublishPreferred(force: true);
    }

    public async Task<bool> SeekAsync(double seconds)
    {
        if (!double.IsFinite(seconds)) return false;

        PlaybackSnapshot? before;
        GlobalSystemMediaTransportControlsSession? session;
        long request;
        lock (playbackLock)
        {
            request = Interlocked.Increment(ref seekGeneration);
            before = Current;
            session = before?.SourceKind == "smtc" && !timelineTracker.IsFrozenTimeline ? active : null;
        }

        try
        {
            if (session is not null && session.GetPlaybackInfo().Controls.IsPlaybackPositionEnabled)
            {
                var position = TimeSpan.FromSeconds(Math.Max(0, seconds)).Ticks;
                var start = session.GetTimelineProperties().StartTime.Ticks;
                if (await session.TryChangePlaybackPositionAsync(checked(start + position)))
                    return true;
            }
        }
        catch (Exception e) when (e is COMException or InvalidOperationException or OverflowException or ArgumentException)
        {
        }

        lock (playbackLock)
        {
            if (request == seekGeneration && before is not null && Current is { } current &&
                before.SourceKind == current.SourceKind && before.AppId == current.AppId &&
                SameTrack(before.Track, current.Track))
                ApplyLocalSeekCore(seconds, current.Track.Duration);
        }
        return false;
    }

    private GlobalSystemMediaTransportControlsSession? CurrentSmtcSession =>
        Current?.SourceKind == "smtc" ? active : null;

    public async Task<bool> ToggleAsync() =>
        CurrentSmtcSession is { } session && await session.TryTogglePlayPauseAsync();

    public async Task<bool> PreviousAsync() =>
        CurrentSmtcSession is { } session && await session.TrySkipPreviousAsync();

    public async Task<bool> NextAsync() =>
        CurrentSmtcSession is { } session && await session.TrySkipNextAsync();

    public async Task<string> BuildDiagnosticsReportAsync()
    {
        var lines = new List<string>
        {
            $"Selection: {Selection}",
            $"SourceKind: {Current?.SourceKind ?? "none"}",
            $"RawState: {lastRawState}",
            $"CleanedState: {DescribeSnapshot(Current)}",
            "SMTC sessions:"
        };

        if (manager is not null)
        {
            foreach (var session in manager.GetSessions())
            {
                try
                {
                    var props = await session.TryGetMediaPropertiesAsync();
                    var timeline = session.GetTimelineProperties();
                    var playback = session.GetPlaybackInfo();
                    var allows = PlayerCatalog.Allows(
                        session.SourceAppUserModelId,
                        props.Title,
                        props.Artist,
                        Selection);

                    lines.Add(
                        $"AppId={session.SourceAppUserModelId} " +
                        $"Status={playback.PlaybackStatus} " +
                        $"Title={props.Title} Artist={props.Artist} " +
                        $"Duration={(timeline.EndTime - timeline.StartTime).TotalSeconds:F2} " +
                        $"Position={(timeline.Position - timeline.StartTime).TotalSeconds:F2} " +
                        $"Rate={PlaybackTimelineTracker.SanitizeRate(playback.PlaybackRate):F2} " +
                        $"RawRate={playback.PlaybackRate?.ToString("F2") ?? "null"} " +
                        $"LastUpdatedTime={timeline.LastUpdatedTime:O} " +
                        $"TimelineMode={(session == active ? smtcSnapshot?.TimelineMode ?? "smtc_live" : "smtc_live")} " +
                        $"CanSeek={playback.Controls.IsPlaybackPositionEnabled} Allows={allows}");
                }
                catch (Exception e) when (
                    e is COMException or InvalidOperationException)
                {
                    lines.Add($"SessionError={e.Message}");
                }
            }
        }

        lines.AddRange(fallback.DescribeCurrentState());
        return string.Join(Environment.NewLine, lines);
    }

    private static string DescribeSnapshot(PlaybackSnapshot? snapshot)
    {
        if (snapshot is null)
            return "none";

        return
            $"AppId={snapshot.AppId} Platform={snapshot.Track.Platform} " +
            $"Title={snapshot.Track.Title} Artist={snapshot.Track.Artist} " +
            $"Playing={snapshot.Playing} Position={snapshot.Position:F2} " +
            $"EstimatedTimeline={snapshot.IsEstimatedTimeline} TimelineMode={snapshot.TimelineMode} " +
            $"Rate={snapshot.Rate:F2} RawRate={snapshot.RawRate:F2}";
    }

    private static bool SameTrack(Track first, Track second) =>
        first.Platform.Equals(second.Platform, StringComparison.OrdinalIgnoreCase) &&
        first.Title.Equals(second.Title, StringComparison.Ordinal) &&
        first.Artist.Equals(second.Artist, StringComparison.Ordinal);

    private void Unsubscribe(GlobalSystemMediaTransportControlsSession session)
    {
        session.MediaPropertiesChanged -= MediaChanged;
        session.PlaybackInfoChanged -= PlaybackChanged;
        session.TimelinePropertiesChanged -= TimelineChanged;
    }

    public void Dispose()
    {
        disposed = true;
        Interlocked.Increment(ref generation);

        fallbackTimer?.Dispose();
        fallbackTimer = null;
        fallback.Dispose();

        if (manager is not null)
        {
            manager.SessionsChanged -= SessionsChanged;
            manager.CurrentSessionChanged -= CurrentSessionChanged;
        }

        foreach (var session in observed)
            Unsubscribe(session);

        observed.Clear();
        artworkCache.Clear();
        artworkOrder.Clear();
        active = null;
        manager = null;
    }
}
