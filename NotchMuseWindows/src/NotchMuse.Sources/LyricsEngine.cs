using System.Diagnostics;
using System.Globalization;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed record EngineResult(SelectionDecision Decision, IReadOnlyList<SourceResult> Sources, bool Cached = false);

public sealed class LyricsEngine(IReadOnlyList<ILyricsSource> sources)
{
    private static readonly TimeSpan SourceTimeout = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan RetryTimeout = TimeSpan.FromSeconds(3.5);

    private readonly Dictionary<Track, (DateTimeOffset Expires, EngineResult Result)> cache = new();
    private readonly object cacheLock = new();

    public static LyricsEngine Create(HttpClient client, bool preview = false) =>
        new([new LrclibSource(client), new NetEaseSource(client), new QqSource(client),
            new KugouSource(client), new LrcMuxSource(client), new SodaSource(client),
            new AmllLyricsSource(client, AmllLyricsSource.GetCachePath(preview))]);

    private static bool IsTransientError(SourceResult result) =>
        result.Status == "error" && result.Error is
            "request_timeout" or "network_or_tls_failure" or
            "provider_http_500" or "provider_http_502" or "provider_http_503" or "provider_http_504";

    public async Task<EngineResult> FindAsync(Track track, CancellationToken ct, bool force = false)
    {
        ct.ThrowIfCancellationRequested();
        if (LyricsSelection.IsExplicitInstrumental(track.Title, track.Album))
            return new(LyricsSelection.Select([], track), []);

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
            results.Add(await completed.ConfigureAwait(false));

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
            var candidate = await source.FetchAsync(track, timeout.Token).WaitAsync(timeout.Token).ConfigureAwait(false);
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
