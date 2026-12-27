using System.Diagnostics;
using System.Globalization;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed record EngineResult(SelectionDecision Decision, IReadOnlyList<SourceResult> Sources, bool Cached = false);

public sealed class LyricsEngine(IReadOnlyList<ILyricsSource> sources, ManualLyricsStore? manualStore = null,
    PublicLyricsMappingStore? publicMappings = null)
{
    private static readonly TimeSpan SourceTimeout = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan RetryTimeout = TimeSpan.FromSeconds(3.5);

    private readonly Dictionary<Track, (DateTimeOffset Expires, EngineResult Result)> cache = new();
    private readonly object cacheLock = new();

    public static LyricsEngine Create(HttpClient client, bool preview = false, SodaLocalQueueIndex? sodaQueue = null,
        ManualLyricsStore? manualStore = null, PublicLyricsMappingStore? publicMappings = null,
        NetEaseLocalQueueIndex? netEaseQueue = null, KuGouLocalLyricCache? kuGouCache = null) =>
        new([new LrclibSource(client), new NetEaseSource(client, netEaseQueue), new QqSource(client),
            new KugouSource(client, kuGouCache), new LrcMuxSource(client), new SodaSource(client, sodaQueue),
            new AmllLyricsSource(client, AmllLyricsSource.GetCachePath(preview))], manualStore, publicMappings);

    internal static bool IsProviderFailure(Exception error, CancellationToken ct) =>
        !ct.IsCancellationRequested && error is HttpRequestException or OperationCanceledException or IOException or
            System.Text.Json.JsonException or InvalidDataException or FormatException or InvalidOperationException;

    public async Task<IReadOnlyList<LyricsCandidate>> SearchManualCandidatesAsync(string title, string artist,
        Track track, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(title)) return [];
        var unchanged = title.Trim() == track.Title.Trim() && artist.Trim() == track.Artist.Trim();
        var query = track with { Title = title.Trim(), Artist = artist.Trim(), LyricsLookup = null,
            NativeId = unchanged ? track.NativeId : null, Isrc = unchanged ? track.Isrc : null };
        var results = await Task.WhenAll(sources.Select(async source =>
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(10));
            try
            {
                return source switch
                {
                    HttpLyricsSource http => await http.SearchManualAsync(query, deadline.Token).ConfigureAwait(false),
                    AmllLyricsSource amll => await amll.SearchManualAsync(query, deadline.Token).ConfigureAwait(false),
                    _ => Array.Empty<LyricsCandidate>()
                };
            }
            catch (Exception e) when (IsProviderFailure(e, ct)) { return Array.Empty<LyricsCandidate>(); }
        })).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        return results.SelectMany(rows => rows).OrderByDescending(candidate => candidate.MatcherScore)
            .ThenBy(candidate => candidate.Provider, StringComparer.Ordinal).ToArray();
    }

    public async Task<LyricsCandidate?> LoadManualCandidateAsync(LyricsCandidate candidate, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (candidate.Document.Lines.Count > 0) return candidate;
        if (string.IsNullOrWhiteSpace(candidate.Id)) return null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(SourceTimeout);
        try
        {
            var source = sources.FirstOrDefault(source => source.Name == candidate.Provider);
            var loaded = source switch
            {
                HttpLyricsSource http => await http.LoadManualAsync(candidate, deadline.Token).ConfigureAwait(false),
                AmllLyricsSource amll => await amll.LoadManualAsync(candidate, deadline.Token).ConfigureAwait(false),
                _ => null
            };
            ct.ThrowIfCancellationRequested();
            return loaded is { Document.Lines.Count: > 0 } && loaded.Id == candidate.Id ? loaded : null;
        }
        catch (Exception e) when (IsProviderFailure(e, ct)) { return null; }
    }

    private static EngineResult OverrideResult(Track track, LyricsCandidate candidate, string reason)
    {
        double? duration = !track.HasKnownDuration && double.IsFinite(candidate.Duration) && candidate.Duration > 1
            ? candidate.Duration : null;
        if (candidate.Evidence == LyricsEvidence.UserContribution)
            candidate = candidate with { Evidence = LyricsEvidence.TimedLyrics };
        return new(new(candidate, reason, new Dictionary<string, string>(), duration,
            track.HasKnownDuration ? DurationSource.PlayerReported :
            duration is not null ? DurationSource.EstimatedFromLyrics : DurationSource.Unknown), []);
    }

    private static bool IsTransientError(SourceResult result) =>
        result.Status == "error" && result.Error is
            "request_timeout" or "network_or_tls_failure" or
            "provider_http_500" or "provider_http_502" or "provider_http_503" or "provider_http_504";

    public async Task<EngineResult> FindAsync(Track track, CancellationToken ct, bool force = false,
        bool automaticOnly = false, string? manualRecordingKey = null)
    {
        ct.ThrowIfCancellationRequested();
        if (!automaticOnly && manualStore?.Get(manualRecordingKey ?? ManualLyricsStore.RecordingKey(track))?.Candidate is
            { Document.Lines.Count: > 0 } manual)
            return OverrideResult(track, manual, "manual_override");

        if (LyricsSelection.IsExplicitInstrumental(track.Title, track.Album))
            return new(LyricsSelection.Select([], track), []);

        if (track.Platform == "kugou" &&
            sources.OfType<KugouSource>().FirstOrDefault() is { } kugou &&
            await kugou.FindLocalAsync(track, ct).ConfigureAwait(false) is { } local)
        {
            var localDecision = LyricsSelection.Select([local], track);
            if (localDecision.Winner is not null)
                return new(localDecision, [new("Kugou", local, "candidate", null, 0)]);
        }

        if (!automaticOnly && publicMappings is { } mappings && track.HasKnownDuration && track.Platform != "unknown")
        {
            await mappings.RefreshAsync(ct).ConfigureAwait(false);
            if (mappings.Lookup(track) is { } mapping && await LoadManualCandidateAsync(
                new(mapping.Provider, mapping.Provider.ToLowerInvariant(), mapping.ProviderId, track.Title, track.Artist,
                    track.Album, mapping.ExpectedDuration, new([])), ct).ConfigureAwait(false) is { } shared &&
                mappings.Lookup(track) == mapping && double.IsFinite(shared.Duration) && shared.Duration > 0 &&
                Math.Abs(shared.Duration - track.Duration) <= (mapping.DurationTolerance ?? 5) &&
                PublicLyricsMappingStore.VersionTags(shared.Title, shared.Album).SetEquals(mapping.VersionTags) &&
                !LyricsSelection.IsExplicitInstrumental(shared.Title, shared.Album ?? "") &&
                !shared.Document.HasTimingAnomaly)
                return OverrideResult(track, shared, "public_mapping");
        }

        if (track.LyricsLookup is { } lookup)
            track = track with { Title = lookup.Title, Artist = lookup.Artist, LyricsLookup = null };

        lock (cacheLock)
        {
            if (!force && cache.TryGetValue(track, out var hit) && hit.Expires > DateTimeOffset.UtcNow)
                return hit.Result with { Cached = true };
        }

        var results = new List<SourceResult>(sources.Count);

        using var roundCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var pending = sources.ToDictionary(source => Fetch(source, track, roundCts.Token, SourceTimeout));
        while (pending.Count > 0)
        {
            var completed = await Task.WhenAny(pending.Keys).WaitAsync(ct).ConfigureAwait(false);
            pending.Remove(completed);
            var completedResult = await completed.ConfigureAwait(false);
            results.Add(completedResult);

            if (completedResult.Candidate is { LiveIdentityVerified: true, Evidence: LyricsEvidence.TimedLyrics,
                    Document.Lines.Count: > 0, Document.HasTimingAnomaly: false } liveHit &&
                liveHit.Platform == track.Platform &&
                liveHit is ({ Provider: "Soda", Platform: "soda" } or { Provider: "NetEase", Platform: "netease" } or
                    { Provider: "Kugou", Platform: "kugou" }) &&
                LyricsSelection.Rejection(liveHit, track) is null)
                break;

            if (!track.HasKnownDuration || pending.Count == 0)
                continue;

            // Drain completed tasks before deciding which supplemental requests to cancel.
            if (pending.Keys.Any(task => task.IsCompleted))
                continue;

            // All primary sources and the active Soda player source must finish.
            if (pending.Values.Any(source =>
                source.Name is not ("LRCMux" or "Soda" or "AMLL") ||
                (source.Name == "Soda" && track.Platform == "soda")))
                continue;

            var winner = LyricsSelection.Select(
                results.Select(result => result.Candidate).OfType<LyricsCandidate>(), track).Winner;
            if (winner is not null && winner.Provider != "LRCMux")
                break;
        }

        roundCts.Cancel();

        var decision = LyricsSelection.Select(
            results.Select(result => result.Candidate).OfType<LyricsCandidate>(), track);
        if (decision.Winner is null && decision.Reason != "instrumental_recording")
        {
            var retryProviders = results.Where(IsTransientError)
                .Select(result => result.Provider)
                .ToHashSet(StringComparer.Ordinal);

            if (retryProviders.Count > 0)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(150), ct).ConfigureAwait(false);
                var retries = sources.Where(source => retryProviders.Contains(source.Name))
                    .Select(source => Fetch(source, track, ct, RetryTimeout));
                foreach (var recovered in await Task.WhenAll(retries).ConfigureAwait(false))
                {
                    var index = results.FindIndex(existing => existing.Provider == recovered.Provider);
                    if (index >= 0) results[index] = recovered;
                }

                decision = LyricsSelection.Select(
                    results.Select(result => result.Candidate).OfType<LyricsCandidate>(), track);
            }
        }

        ct.ThrowIfCancellationRequested();
        var result = new EngineResult(decision, results);
        if (decision.Winner is not null || decision.Reason == "instrumental_recording")
        {
            var expiration = DateTimeOffset.UtcNow.AddMinutes(decision.Winner is null ? 1 : 10);
            lock (cacheLock)
            {
                if (cache.Count >= 64 && !cache.ContainsKey(track))
                    cache.Remove(cache.MinBy(entry => entry.Value.Expires).Key);

                cache[track] = (expiration, result);
            }
        }

        return result;
    }

    private static async Task<SourceResult> Fetch(
        ILyricsSource source, Track track, CancellationToken ct, TimeSpan budget)
    {
        var clock = Stopwatch.StartNew();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(budget);
        try
        {
            var candidate = await (source is KugouSource online && track.Platform == "kugou"
                ? online.FetchOnlineAsync(track, timeout.Token) : source.FetchAsync(track, timeout.Token)).WaitAsync(timeout.Token).ConfigureAwait(false);
            return new(source.Name, candidate, candidate is null ? "no_candidate" : "candidate",
                ElapsedMs: clock.Elapsed.TotalMilliseconds);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or
            System.Text.Json.JsonException or InvalidDataException or FormatException or InvalidOperationException)
        {
            var reason = e switch
            {
                OperationCanceledException => "request_timeout",
                HttpRequestException h when h.StatusCode is { } status =>
                    "provider_http_" + ((int)status).ToString(CultureInfo.InvariantCulture),
                HttpRequestException => "network_or_tls_failure",
                _ => "invalid_provider_payload"
            };
            return new(source.Name, null, "error", reason, clock.Elapsed.TotalMilliseconds);
        }
    }
}
