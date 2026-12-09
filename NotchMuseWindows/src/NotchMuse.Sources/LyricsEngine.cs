using System.Diagnostics;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed record EngineResult(SelectionDecision Decision, IReadOnlyList<SourceResult> Sources, bool Cached = false);

public sealed class LyricsEngine(IReadOnlyList<ILyricsSource> sources)
{
    private readonly Dictionary<Track, (DateTimeOffset Expires, EngineResult Result)> cache = new();
    private readonly object cacheLock = new();

    public static LyricsEngine Create(HttpClient client) =>
        new([new LrclibSource(client), new NetEaseSource(client), new QqSource(client), new KugouSource(client), new LrcMuxSource(client), new SodaSource(client)]);

    private static TimeSpan SourceTimeout(string name) => name switch
    {
        "LRCLIB" => TimeSpan.FromMilliseconds(7000),
        "NetEase" => TimeSpan.FromMilliseconds(7000),
        "QQ" => TimeSpan.FromMilliseconds(7000),
        "Kugou" => TimeSpan.FromMilliseconds(7500),
        "LRCMux" => TimeSpan.FromMilliseconds(6000),
        "Soda" => TimeSpan.FromMilliseconds(2500),
        _ => TimeSpan.FromMilliseconds(7000)
    };

    private static bool IsTransientError(SourceResult r) =>
        r.Status == "error" && r.Error is "request_timeout" or "network_or_tls_failure";

    public async Task<EngineResult> FindAsync(Track track, CancellationToken ct, bool force = false)
    {
        if (LyricsSelection.IsExplicitInstrumental(track.Title))
        {
            ct.ThrowIfCancellationRequested();
            return new(LyricsSelection.Select([], track), []);
        }
        if (track.LyricsLookup is { } lookup)
            track = track with { Title = lookup.Title, Artist = lookup.Artist, LyricsLookup = null };
        lock (cacheLock)
            if (!force && cache.TryGetValue(track, out var hit) && hit.Expires > DateTimeOffset.UtcNow)
                return hit.Result with { Cached = true };

        var results = new List<SourceResult>(sources.Count);

        using var roundCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var pending = sources.ToDictionary(s => Fetch(s, track, roundCts.Token), s => s);
        var netEaseDone = !sources.Any(s => s.Name == "NetEase");
        while (pending.Count > 0)
        {
            var completed = await Task.WhenAny(pending.Keys).WaitAsync(ct).ConfigureAwait(false);
            pending.Remove(completed);
            var item = await completed.ConfigureAwait(false);
            results.Add(item);
            if (item.Provider == "NetEase") netEaseDone = true;

            // Unknown-duration selection needs the full set of sources to rule out another recording.
            if (!netEaseDone || !track.HasKnownDuration) continue;
            var arrived = results.Where(r => r.Candidate is not null).Select(r => r.Candidate!).ToArray();
            var winner = LyricsSelection.Select(arrived, track).Winner;
            if (winner is null || pending.Values.Any(source => CanOutrank(source.Name, winner, track))) continue;

            // A pair near the browser's reported duration can precede the audio take.
            if (track.IsMusicVideo && track.Platform == "youtube" &&
                string.IsNullOrEmpty(track.NativeId) && string.IsNullOrEmpty(track.Isrc) &&
                Math.Abs(track.Duration - winner.Duration) <= 5) continue;

            var direct = arrived.Where(c => c.Provider != "LRCMux" && c.Evidence == LyricsEvidence.TimedLyrics &&
                !string.IsNullOrWhiteSpace(c.Platform) && LyricsSelection.Rejection(c, track) is null).ToArray();
            var agrees = direct.Any(a => direct.Any(b => a.Provider != b.Provider && a.Platform != b.Platform &&
                LyricsSelection.TimelinesAgree(a, b) && LyricsSelection.Disagreement(a, b) is null &&
                (a == winner || LyricsSelection.TimelinesAgree(a, winner))));
            if (agrees && !direct.Any(a => direct.Any(b => a.Provider != b.Provider &&
                LyricsSelection.Disagreement(a, b) is not null))) break;
        }
        roundCts.Cancel();

        var decision = LyricsSelection.Select(results.Where(r => r.Candidate is not null).Select(r => r.Candidate!), track);
        if (decision.Winner is null && decision.Reason != "instrumental_recording")
        {
            var retryProviders = results.Where(r => IsTransientError(r) || r.Provider == "LRCMux" && r.Candidate is null)
                .Select(r => r.Provider).ToHashSet(StringComparer.Ordinal);
            var retries = sources.Where(s => retryProviders.Contains(s.Name)).Select(s => Fetch(s, track, ct));
            foreach (var recovered in await Task.WhenAll(retries).ConfigureAwait(false))
            {
                if (recovered.Provider != "LRCMux" && recovered.Candidate is null) continue;
                results.RemoveAll(existing => existing.Provider == recovered.Provider);
                results.Add(recovered);
            }
            decision = LyricsSelection.Select(results.Where(r => r.Candidate is not null).Select(r => r.Candidate!), track);
        }

        ct.ThrowIfCancellationRequested();
        var result = new EngineResult(decision, results);
        // Never cache transient network errors as a no-lyrics result.
        if (decision.Winner is not null || decision.Reason == "instrumental_recording" || results.All(r => r.Status != "error"))
        {
            lock (cacheLock)
            {
                if (cache.Count >= 64) cache.Remove(cache.MinBy(kv => kv.Value.Expires).Key);
                cache[track] = (DateTimeOffset.UtcNow.AddMinutes(decision.Winner is null ? 1 : 30), result);
            }
        }
        return result;
    }

    private static bool CanOutrank(string provider, LyricsCandidate winner, Track track) =>
        LyricsSelection.SourceRank(provider) < LyricsSelection.SourceRank(winner.Provider) ||
        winner.Platform != track.Platform && provider.Equals(track.Platform, StringComparison.OrdinalIgnoreCase) ||
        !string.IsNullOrEmpty(track.NativeId) || !string.IsNullOrEmpty(track.Isrc);

    private static async Task<SourceResult> Fetch(ILyricsSource source, Track track, CancellationToken ct)
    {
        var clock = Stopwatch.StartNew();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(SourceTimeout(source.Name));
        try
        {
            var candidate = await source.FetchAsync(track, timeout.Token).WaitAsync(timeout.Token).ConfigureAwait(false);
            return new(source.Name, candidate, candidate is null ? "no_candidate" : "candidate", ElapsedMs: clock.Elapsed.TotalMilliseconds);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidDataException or FormatException or InvalidOperationException)
        {
            var reason = e switch
            {
                OperationCanceledException => "request_timeout",
                HttpRequestException h when h.StatusCode is not null => "provider_http_" + h.StatusCode.Value.ToString(),
                HttpRequestException => "network_or_tls_failure",
                _ => "invalid_provider_payload"
            };
            return new(source.Name, null, "error", reason, clock.Elapsed.TotalMilliseconds);
        }
    }
}
