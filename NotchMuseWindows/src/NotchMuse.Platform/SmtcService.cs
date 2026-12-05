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
    string SourceKind = "smtc");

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
    private Timer? fallbackTimer;
    private int fallbackBusy;
    private long generation;
    private bool disposed;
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
        Selection = selection;
        await RefreshAsync();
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
        if (disposed || active is not null || Interlocked.Exchange(ref fallbackBusy, 1) == 1)
            return;

        _ = SafeFallbackRefreshAsync();
    }

    private async Task SafeFallbackRefreshAsync()
    {
        try
        {
            await Task.Run(() =>
            {
                if (disposed || active is not null)
                    return;

                var snapshot = fallback.Probe(Selection);
                ApplyFallback(snapshot);
            });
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

    private void ApplyFallback(DesktopFallbackSnapshot? snapshot)
    {
        if (disposed || active is not null)
            return;

        if (snapshot is null)
        {
            if (Current?.SourceKind == "fallback")
            {
                Current = null;
                Changed?.Invoke(null);
            }

            return;
        }

        var track = MediaMetadataSanitizer.Clean(new Track(
            snapshot.Title,
            snapshot.Artist,
            "",
            0,
            Platform: snapshot.Platform,
            EstimatedTimeline: true), Selection == "all");

        if (string.IsNullOrWhiteSpace(track.Title))
            return;

        var next = new PlaybackSnapshot(
            snapshot.ProcessName,
            track,
            snapshot.IsPlaying,
            snapshot.Position,
            snapshot.CapturedAt,
            1,
            null,
            true,
            "fallback");

        if (Current is null ||
            Current.SourceKind != next.SourceKind ||
            Current.Playing != next.Playing ||
            !SameTrack(Current.Track, next.Track) ||
            Math.Abs(Current.Position - next.Position) > 1.5)
        {
            Current = next;
            Changed?.Invoke(next);
        }
        else
        {
            Current = next;
        }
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

            active = session;
            Current = new PlaybackSnapshot(
                session.SourceAppUserModelId,
                track,
                playback.PlaybackStatus ==
                    GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                (timeline.Position - timeline.StartTime).TotalSeconds,
                DateTimeOffset.UtcNow,
                playback.PlaybackRate ?? 1,
                artwork,
                false,
                "smtc");

            Changed?.Invoke(Current);
            return;
        }

        active = null;
        if (Current?.SourceKind == "smtc")
        {
            Current = null;
            Changed?.Invoke(null);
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

    public async Task<bool> SeekAsync(double seconds)
    {
        var session = active;
        if (session is null ||
            !session.GetPlaybackInfo().Controls.IsPlaybackPositionEnabled ||
            !double.IsFinite(seconds))
            return false;

        try
        {
            return await session.TryChangePlaybackPositionAsync(
                session.GetTimelineProperties().StartTime.Ticks +
                TimeSpan.FromSeconds(Math.Max(0, seconds)).Ticks);
        }
        catch (COMException)
        {
            return false;
        }
    }

    public async Task<bool> ToggleAsync() =>
        active is not null && await active.TryTogglePlayPauseAsync();

    public async Task<bool> PreviousAsync() =>
        active is not null && await active.TrySkipPreviousAsync();

    public async Task<bool> NextAsync() =>
        active is not null && await active.TrySkipNextAsync();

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
                        $"Allows={allows}");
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
            $"EstimatedTimeline={snapshot.IsEstimatedTimeline}";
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
