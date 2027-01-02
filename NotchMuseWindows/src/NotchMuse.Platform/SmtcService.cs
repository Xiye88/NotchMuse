using NotchMuse.Core;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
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
    double RawStartTimeSeconds = 0,
    double RawEndTimeSeconds = 0,
    double RawPositionSeconds = 0,
    DateTimeOffset LastUpdatedTimeUtc = default,
    string RawPlaybackStatus = "",
    double? RawPlaybackRate = null,
    string RawTitle = "",
    string RawArtist = "",
    string RawAlbum = "",
    bool CanSeek = false);

public sealed class SmtcService : IDisposable
{
    private const int MaxArtworkCacheEntries = 3;
    private const uint MaxArtworkBytes = 2 * 1024 * 1024;

    private GlobalSystemMediaTransportControlsSessionManager? manager;
    private GlobalSystemMediaTransportControlsSession? active;
    private readonly HashSet<GlobalSystemMediaTransportControlsSession> observed = [];
    private readonly Dictionary<string, byte[]?> artworkCache = new(StringComparer.Ordinal);
    private readonly object artworkLock = new();
    private readonly Queue<string> artworkOrder = new();
    private readonly Dictionary<string, (string Hash, string TrackKey)> lastBrowserArtwork =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> ignoredBrowserArtworkHashes = new(StringComparer.Ordinal);
    private long generation;
    private bool disposed;

    public string Selection { get; private set; } = "auto";
    public PlaybackSnapshot? Current { get; private set; }
    public event Action<PlaybackSnapshot?>? Changed;
    public event Action<string>? Error;

    public async Task StartAsync()
    {
        var currentManager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        if (currentManager is null)
            return;

        manager = currentManager;
        currentManager.SessionsChanged += SessionsChanged;
        currentManager.CurrentSessionChanged += CurrentSessionChanged;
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
        var currentManager = manager;
        if (currentManager is null || disposed)
            return;

        GlobalSystemMediaTransportControlsSession[] sessions;
        try
        {
            sessions = currentManager.GetSessions()?
                .Where(s => s is not null)
                .Select(s => s!)
                .ToArray() ?? [];
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            return;
        }

        foreach (var old in observed.Where(s => !sessions.Contains(s)).ToArray())
        {
            Unsubscribe(old);
            observed.Remove(old);
        }

        foreach (var session in sessions.Where(s => !observed.Contains(s)))
        {
            observed.Add(session);
            try
            {
                session.MediaPropertiesChanged += MediaChanged;
                session.PlaybackInfoChanged += PlaybackChanged;
                session.TimelinePropertiesChanged += TimelineChanged;
            }
            catch (Exception e) when (e is COMException or InvalidOperationException)
            {
                observed.Remove(session);
                Unsubscribe(session);
            }
        }
    }

    private async void SessionsChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        SessionsChangedEventArgs args)
    {
        try
        {
            RefreshSessions();
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            Error?.Invoke(e.Message);
        }

        await SafeRefresh();
    }

    private async void CurrentSessionChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        CurrentSessionChangedEventArgs args) =>
        await SafeRefresh();

    private async void MediaChanged(
        GlobalSystemMediaTransportControlsSession sender,
        MediaPropertiesChangedEventArgs args) =>
        await SafeRefresh(sender);

    private async void PlaybackChanged(
        GlobalSystemMediaTransportControlsSession sender,
        PlaybackInfoChangedEventArgs args) =>
        await SafeRefresh();

    private async void TimelineChanged(
        GlobalSystemMediaTransportControlsSession sender,
        TimelinePropertiesChangedEventArgs args) =>
        await SafeRefresh();

    private async Task SafeRefresh(
        GlobalSystemMediaTransportControlsSession? mediaChangedSession = null)
    {
        try
        {
            await RefreshAsync(mediaChangedSession);
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            Error?.Invoke(e.Message);
        }
    }

    private static bool IsPlaying(GlobalSystemMediaTransportControlsSession session)
    {
        try
        {
            return session.GetPlaybackInfo()?.PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            return false;
        }
    }

    private async Task RefreshAsync(
        GlobalSystemMediaTransportControlsSession? mediaChangedSession = null)
    {
        var currentManager = manager;
        if (currentManager is null || disposed)
            return;

        var request = Interlocked.Increment(ref generation);
        GlobalSystemMediaTransportControlsSession? preferred;
        GlobalSystemMediaTransportControlsSession[] sessions;

        try
        {
            preferred = currentManager.GetCurrentSession();
            sessions = currentManager.GetSessions()?
                .Where(s => s is not null)
                .Select(s => s!)
                .ToArray() ?? [];
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            return;
        }

        var ordered = sessions
            .OrderByDescending(IsPlaying)
            .ThenByDescending(s => s == preferred)
            .ToArray();

        var skippedPlayingBrowser = false;
        foreach (var session in ordered)
        {
            string appId;
            try
            {
                appId = session.SourceAppUserModelId;
            }
            catch (Exception e) when (e is COMException or InvalidOperationException)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(appId) ||
                PlayerCatalog.IsBlacklisted(appId))
            {
                continue;
            }

            GlobalSystemMediaTransportControlsSessionMediaProperties? props = null;
            GlobalSystemMediaTransportControlsSessionTimelineProperties? timeline = null;
            GlobalSystemMediaTransportControlsSessionPlaybackInfo? playback = null;
            IRandomAccessStreamReference? thumbnail = null;
            var rawTitle = "";
            var rawArtist = "";
            var rawAlbum = "";
            var rawStart = 0d;
            var rawEnd = 0d;
            var rawPosition = 0d;
            var lastUpdated = default(DateTimeOffset);
            var playbackStatus = GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed;
            double? rawRate = null;
            var canSeek = false;

            try
            {
                props = await session.TryGetMediaPropertiesAsync();
                if (request != Interlocked.Read(ref generation) || disposed)
                    return;

                if (props is null)
                    continue;

                rawTitle = props.Title ?? "";
                rawArtist = props.Artist ?? "";
                rawAlbum = props.AlbumTitle ?? "";

                timeline = session.GetTimelineProperties();
                if (timeline is null)
                    continue;

                rawStart = timeline.StartTime.TotalSeconds;
                rawEnd = timeline.EndTime.TotalSeconds;
                rawPosition = timeline.Position.TotalSeconds;
                lastUpdated = timeline.LastUpdatedTime.ToUniversalTime();

                playback = session.GetPlaybackInfo();
                if (playback is null)
                    continue;

                playbackStatus = playback.PlaybackStatus;
                rawRate = playback.PlaybackRate;
                canSeek = playback.Controls?.IsPlaybackPositionEnabled ?? false;
                thumbnail = props.Thumbnail;
            }
            catch (Exception e) when (e is COMException or InvalidOperationException)
            {
                continue;
            }

            if (props is null || timeline is null || playback is null)
                continue;

            var duration = rawEnd - rawStart;
            var isBrowser = PlayerCatalog.IsBrowser(appId);
            var playing = playbackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

            if (skippedPlayingBrowser && !playing)
                continue;

            if (!PlayerCatalog.Allows(
                    appId,
                    rawTitle,
                    Selection,
                    rawArtist,
                    rawAlbum,
                    duration))
            {
                if (isBrowser && playing)
                    skippedPlayingBrowser = true;

                continue;
            }

            var profile = PlayerCatalog.Identify(appId);
            var track = MediaMetadataSanitizer.Clean(
                new(
                    rawTitle,
                    rawArtist,
                    rawAlbum,
                    duration,
                    Platform: profile?.Id ?? (isBrowser
                        ? MediaMetadataSanitizer.WebPlatform(rawTitle)
                        : null) ?? "unknown"),
                Selection == "all");

            if (string.IsNullOrWhiteSpace(track.Title))
                continue;

            var cacheKey = $"{appId}|{track.Title}|{track.Artist}|{track.Album}";
            byte[]? artwork;
            bool cached;

            lock (artworkLock)
                cached = artworkCache.TryGetValue(cacheKey, out artwork);

            if (request != Interlocked.Read(ref generation) || disposed)
                return;

            var initial = new PlaybackSnapshot(
                appId,
                track,
                playing,
                Math.Max(0, rawPosition - rawStart),
                DateTimeOffset.UtcNow,
                playing ? PlaybackClockTracker.NormalizeRate(rawRate) : rawRate ?? 1,
                artwork,
                RawStartTimeSeconds: rawStart,
                RawEndTimeSeconds: rawEnd,
                RawPositionSeconds: rawPosition,
                LastUpdatedTimeUtc: lastUpdated,
                RawPlaybackStatus: playbackStatus.ToString(),
                RawPlaybackRate: rawRate,
                RawTitle: rawTitle,
                RawArtist: rawArtist,
                RawAlbum: rawAlbum,
                CanSeek: canSeek);

            active = session;
            Current = initial;
            Changed?.Invoke(initial);

            var retryBrowserArtwork =
                isBrowser && artwork is null && session == mediaChangedSession;
            if (thumbnail is not null && (!cached || retryBrowserArtwork))
                _ = LoadArtworkAsync(cacheKey, thumbnail, initial);

            return;
        }

        if (request != Interlocked.Read(ref generation) || disposed)
            return;

        active = null;
        Current = null;
        Changed?.Invoke(null);
    }

    private async Task LoadArtworkAsync(
        string key,
        IRandomAccessStreamReference thumbnail,
        PlaybackSnapshot initial)
    {
        byte[]? bytes = null;

        try
        {
            using var stream = await thumbnail.OpenReadAsync();
            if (stream is not null && stream.Size > 0 && stream.Size <= MaxArtworkBytes)
            {
                var size = (uint)stream.Size;
                using var reader = new DataReader(stream.GetInputStreamAt(0));
                await reader.LoadAsync(size);
                var buffer = new byte[size];
                reader.ReadBytes(buffer);
                bytes = buffer;
            }
        }
        catch (Exception e) when (e is COMException or InvalidOperationException or IOException)
        {
            bytes = null;
        }

        lock (artworkLock)
        {
            if (disposed)
                return;

            if (bytes is { Length: > 0 } && PlayerCatalog.IsBrowser(initial.AppId))
            {
                var hash = Convert.ToHexString(SHA256.HashData(bytes));
                if (ignoredBrowserArtworkHashes.Contains(hash))
                {
                    bytes = null;
                }
                else if (lastBrowserArtwork.TryGetValue(initial.AppId, out var prev) &&
                    prev.Hash == hash && prev.TrackKey != key)
                {
                    ignoredBrowserArtworkHashes.Add(hash);
                    if (artworkCache.ContainsKey(prev.TrackKey))
                        artworkCache[prev.TrackKey] = null;

                    bytes = null;
                }
                else
                {
                    lastBrowserArtwork[initial.AppId] = (hash, key);
                }
            }

            if (!artworkCache.ContainsKey(key))
            {
                if (artworkCache.Count >= MaxArtworkCacheEntries)
                    artworkCache.Remove(artworkOrder.Dequeue());

                artworkOrder.Enqueue(key);
            }

            artworkCache[key] = bytes;
        }

        if (!disposed &&
            Current is { } live &&
            live.AppId == initial.AppId &&
            live.Track == initial.Track &&
            live.ArtworkBytes is null &&
            bytes is not null)
        {
            Current = live with { ArtworkBytes = bytes };
            Changed?.Invoke(Current);
        }
    }

    public async Task<bool> SeekAsync(double seconds)
    {
        var session = active;
        if (session is null || !double.IsFinite(seconds))
            return false;

        try
        {
            if (session.GetPlaybackInfo()?.Controls?.IsPlaybackPositionEnabled != true ||
                session.GetTimelineProperties() is not { } timeline)
            {
                return false;
            }

            return await session.TryChangePlaybackPositionAsync(
                timeline.StartTime.Ticks +
                TimeSpan.FromSeconds(Math.Max(0, seconds)).Ticks);
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            return false;
        }
    }

    public async Task<bool> ToggleAsync()
    {
        var session = active;
        if (session is null)
            return false;

        try
        {
            return await session.TryTogglePlayPauseAsync();
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            return false;
        }
    }

    public async Task<bool> PreviousAsync()
    {
        var session = active;
        if (session is null)
            return false;

        try
        {
            return await session.TrySkipPreviousAsync();
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            return false;
        }
    }

    public async Task<bool> NextAsync()
    {
        var session = active;
        if (session is null)
            return false;

        try
        {
            return await session.TrySkipNextAsync();
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            return false;
        }
    }

    public Task PollTimelineAsync()
    {
        var session = active;
        if (manager is null || disposed || session is null || Current is not { } prev)
            return Task.CompletedTask;

        PlaybackSnapshot next;

        try
        {
            if (session.SourceAppUserModelId != prev.AppId)
                return Task.CompletedTask;

            var timeline = session.GetTimelineProperties();
            var playback = session.GetPlaybackInfo();

            if (timeline is null || playback is null)
                return Task.CompletedTask;

            var start = timeline.StartTime.TotalSeconds;
            var end = timeline.EndTime.TotalSeconds;
            var pos = timeline.Position.TotalSeconds;
            var lastUpd = timeline.LastUpdatedTime.ToUniversalTime();
            var status = playback.PlaybackStatus.ToString();
            var playing = playback.PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var rawRate = playback.PlaybackRate;
            var canSeek = playback.Controls?.IsPlaybackPositionEnabled ?? false;

            var changed = Math.Abs(start - prev.RawStartTimeSeconds) > 0.001 ||
                Math.Abs(end - prev.RawEndTimeSeconds) > 0.001 ||
                Math.Abs(pos - prev.RawPositionSeconds) > 0.05 ||
                lastUpd != prev.LastUpdatedTimeUtc ||
                status != prev.RawPlaybackStatus ||
                rawRate != prev.RawPlaybackRate ||
                canSeek != prev.CanSeek;

            if (!changed)
                return Task.CompletedTask;

            var duration = end - start;
            var track = Math.Abs(duration - prev.Track.Duration) > 0.5
                ? prev.Track with { Duration = duration }
                : prev.Track;

            next = prev with
            {
                Track = track,
                Playing = playing,
                Position = Math.Max(0, pos - start),
                CapturedAt = DateTimeOffset.UtcNow,
                Rate = playing ? PlaybackClockTracker.NormalizeRate(rawRate) : rawRate ?? 1,
                RawStartTimeSeconds = start,
                RawEndTimeSeconds = end,
                RawPositionSeconds = pos,
                LastUpdatedTimeUtc = lastUpd,
                RawPlaybackStatus = status,
                RawPlaybackRate = rawRate,
                CanSeek = canSeek
            };
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            return Task.CompletedTask;
        }

        if (disposed ||
            !ReferenceEquals(active, session) ||
            !ReferenceEquals(Current, prev))
        {
            return Task.CompletedTask;
        }

        Current = next;
        Changed?.Invoke(next);
        return Task.CompletedTask;
    }

    private void Unsubscribe(GlobalSystemMediaTransportControlsSession session)
    {
        try
        {
            session.MediaPropertiesChanged -= MediaChanged;
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
        }

        try
        {
            session.PlaybackInfoChanged -= PlaybackChanged;
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
        }

        try
        {
            session.TimelinePropertiesChanged -= TimelineChanged;
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
        }
    }

    public void Dispose()
    {
        disposed = true;
        Interlocked.Increment(ref generation);

        if (manager is not null)
        {
            try
            {
                manager.SessionsChanged -= SessionsChanged;
            }
            catch (Exception e) when (e is COMException or InvalidOperationException)
            {
            }

            try
            {
                manager.CurrentSessionChanged -= CurrentSessionChanged;
            }
            catch (Exception e) when (e is COMException or InvalidOperationException)
            {
            }
        }

        foreach (var session in observed)
            Unsubscribe(session);

        observed.Clear();

        lock (artworkLock)
        {
            artworkCache.Clear();
            artworkOrder.Clear();
            lastBrowserArtwork.Clear();
            ignoredBrowserArtworkHashes.Clear();
        }

        active = null;
        manager = null;
    }
}
