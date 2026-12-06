using System.Diagnostics;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed record EngineResult(SelectionDecision Decision, IReadOnlyList<SourceResult> Sources, bool Cached = false,
    IReadOnlyList<LyricsCandidate>? Candidates = null);

public sealed class LyricsEngine(IReadOnlyList<ILyricsSource> sources)
{
    private static readonly string[] DomesticProviders = ["NetEase", "QQ", "Kugou"];
    private readonly Dictionary<(Track Track, bool AllowBestEffortFallback), (DateTimeOffset Expires, EngineResult Result)> cache = new();
    private readonly object cacheLock = new();

    public static LyricsEngine Create(HttpClient client) =>
        new([new LrclibSource(client), new NetEaseSource(client), new QqSource(client), new KugouSource(client), new LrcMuxSource(client), new SodaSource(client)]);

    private static TimeSpan SourceTimeout(string name) => name switch
    {
        "LRCLIB" => TimeSpan.FromMilliseconds(3800),
        "NetEase" => TimeSpan.FromMilliseconds(3600),
        "QQ" => TimeSpan.FromMilliseconds(3600),
        "Kugou" => TimeSpan.FromMilliseconds(3800),
        "LRCMux" => TimeSpan.FromMilliseconds(3200),
        "Soda" => TimeSpan.FromMilliseconds(1500),
        _ => TimeSpan.FromMilliseconds(4000)
    };

    private static bool IsTransientError(SourceResult r) =>
        r.Status == "error" && r.Error is "request_timeout" or "network_or_tls_failure";

    public async Task<EngineResult> FindAsync(Track track, CancellationToken ct, bool force = false,
        bool allowBestEffortFallback = false)
    {
        if (LyricsSelection.IsExplicitInstrumental(track.Title))
        {
            ct.ThrowIfCancellationRequested();
            return new(LyricsSelection.Select([], track), [], Candidates: []);
        }
        if (track.LyricsLookup is { } lookup)
            track = track with { Title = lookup.Title, Artist = lookup.Artist, LyricsLookup = null };
        var cacheKey = (track, allowBestEffortFallback);
        lock (cacheLock)
            if (!force && cache.TryGetValue(cacheKey, out var hit) && hit.Expires > DateTimeOffset.UtcNow)
                return hit.Result with { Cached = true };

        var directSources = sources.Where(s => s.Name != "LRCMux").ToArray();
        var muxSource = track.Duration > 0 ? sources.FirstOrDefault(s => s.Name == "LRCMux") : null;
        var results = new List<SourceResult>(sources.Count);

        using var roundCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var pending = directSources.ToDictionary(s => Fetch(s, track, roundCts.Token, allowBestEffortFallback), s => s);
        var hasNetEase = directSources.Any(s => s.Name == "NetEase");
        var netEaseDone = !hasNetEase;
        DateTimeOffset? consensusReadyAt = null;
        DateTimeOffset? domesticGraceEndsAt = null;
        SelectionDecision decision = new(null, "no_verified_candidate", new Dictionary<string, string>());

        // Progressive early-exit consensus loop:
        // Never block 7-10s on a slow/stalled straggler (e.g. Kugou) once NetEase + an agreeing direct peer have already answered!
        while (pending.Count > 0)
        {
            Task<SourceResult> completed;
            var graceEndsAt = allowBestEffortFallback ? domesticGraceEndsAt
                : !netEaseDone ? consensusReadyAt?.AddMilliseconds(600) : null;
            if (graceEndsAt.HasValue)
            {
                var remainingGrace = graceEndsAt.Value - DateTimeOffset.UtcNow;
                if (remainingGrace <= TimeSpan.Zero) break;
                var graceDelay = Task.Delay(remainingGrace, ct);
                var winnerTask = await Task.WhenAny(pending.Keys.Cast<Task>().Append(graceDelay)).ConfigureAwait(false);
                if (winnerTask == graceDelay) break;
                completed = (Task<SourceResult>)winnerTask;
            }
            else
            {
                completed = await Task.WhenAny(pending.Keys).ConfigureAwait(false);
            }

            pending.Remove(completed);
            var item = await completed.ConfigureAwait(false);
            results.Add(item);
            if (item.Provider == "NetEase") netEaseDone = true;

            var arrivedCandidates = results.Where(r => r.Candidate is not null).Select(r => r.Candidate!).ToArray();
            if (arrivedCandidates.Length == 0) continue;

            decision = LyricsSelection.Select(arrivedCandidates, track);

            // Fast-exit A: NetEase confirmed instrumental_recording with Tier<=2 or exact album match and no higher-tier source pending
            if (decision.Reason == "instrumental_recording" && netEaseDone &&
                arrivedCandidates.Any(c => c.Provider == "NetEase" && c.Evidence == LyricsEvidence.Instrumental))
            {
                var noHigherTierPossible = string.IsNullOrEmpty(track.NativeId) && string.IsNullOrEmpty(track.Isrc);
                if (noHigherTierPossible) break;
            }

            if (allowBestEffortFallback)
            {
                if (domesticGraceEndsAt is null && DomesticProviders.All(provider => results.Any(r => r.Provider == provider)) &&
                    arrivedCandidates.Any(c => c.Document.Normalized.Count > 0 &&
                        BestEffortLyricsMatcher.Score(track, c, requireLyrics: true) >= 85))
                    domesticGraceEndsAt = DateTimeOffset.UtcNow.AddMilliseconds(400);
                continue;
            }

            // Fast-exit B: 2+ independent direct timed sources already agree with zero conflict!
            var validDirect = arrivedCandidates.Where(c =>
                c.Provider != "LRCMux" && c.Evidence == LyricsEvidence.TimedLyrics &&
                LyricsSelection.Rejection(c, track) is null).ToArray();
            var hasIndependentAgreement = validDirect.Length >= 2 && validDirect.Any(a =>
                validDirect.Any(b => a.Provider != b.Provider && a.Platform != b.Platform && LyricsSelection.TimelinesAgree(a, b)));

            // A pair near the browser's reported duration can precede the audio take.
            // Keep collecting direct sources within the existing deadlines in that case.
            var waitingForBrowserAudio = track.IsMusicVideo && track.Platform == "youtube" &&
                string.IsNullOrEmpty(track.NativeId) && string.IsNullOrEmpty(track.Isrc) &&
                decision.Winner is { } winner && Math.Abs(track.Duration - winner.Duration) <= 5;
            if (decision.Winner is not null && hasIndependentAgreement && !waitingForBrowserAudio)
            {
                if (netEaseDone) break; // NetEase already checked -> return immediately (~0.9-1.5s)!
                consensusReadyAt ??= DateTimeOffset.UtcNow;
            }
        }

        // Cancel any still-in-flight stragglers so sockets release immediately
        roundCts.Cancel();

        var collectedCandidates = results.Where(r => r.Candidate is not null).Select(r => r.Candidate!).ToList();
        decision = LyricsSelection.Select(collectedCandidates, track);

        // Recovery pass: if no winner yet (and NOT confirmed instrumental), retry transient direct timeouts in parallel with LRCMux
        if (decision.Winner is null && decision.Reason != "instrumental_recording" && domesticGraceEndsAt is null)
        {
            var retryTasks = new List<Task<SourceResult>>();
            var failedProviders = results.Where(IsTransientError).Select(r => r.Provider).ToHashSet(StringComparer.Ordinal);
            foreach (var src in directSources.Where(s => failedProviders.Contains(s.Name)))
            {
                retryTasks.Add(Fetch(src, track, ct, allowBestEffortFallback));
            }
            if (muxSource is not null)
            {
                retryTasks.Add(Fetch(muxSource, track, ct, allowBestEffortFallback));
            }

            if (retryTasks.Count > 0)
            {
                var recovered = await Task.WhenAll(retryTasks).ConfigureAwait(false);
                foreach (var r in recovered)
                {
                    if (r.Provider == "LRCMux" || r.Candidate is not null)
                    {
                        results.RemoveAll(existing => existing.Provider == r.Provider);
                        results.Add(r);
                    }
                }
                collectedCandidates = results.Where(r => r.Candidate is not null).Select(r => r.Candidate!).ToList();
                decision = LyricsSelection.Select(collectedCandidates, track);
            }
        }

        if (allowBestEffortFallback && decision.Winner is null && decision.Reason != "instrumental_recording" &&
            BestEffortLyricsMatcher.SelectBest(track, collectedCandidates, minScore: 60, requireLyrics: true) is { } best)
            decision = new(best, "best_effort_selected", decision.Rejected);

        ct.ThrowIfCancellationRequested();
        var candidates = collectedCandidates
            .Where(c => c.Evidence != LyricsEvidence.Instrumental && c.Document.Normalized.Count > 0)
            .OrderByDescending(c => BestEffortLyricsMatcher.Score(track, c, requireLyrics: true))
            .DistinctBy(c => (c.Provider, c.Id))
            .ToArray();
        var result = new EngineResult(decision, results, Candidates: candidates);
        // Never cache transient network errors as a no-lyrics result.
        if (decision.Winner is not null || decision.Reason == "instrumental_recording" || results.All(r => r.Status != "error"))
        {
            lock (cacheLock)
            {
                if (cache.Count >= 64) cache.Remove(cache.MinBy(kv => kv.Value.Expires).Key);
                cache[cacheKey] = (DateTimeOffset.UtcNow.AddMinutes(decision.Winner is null ? 1 : 30), result);
            }
        }
        return result;
    }

    private static async Task<SourceResult> Fetch(ILyricsSource source, Track track, CancellationToken ct, bool allowBestEffortFallback)
    {
        var clock = Stopwatch.StartNew();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(SourceTimeout(source.Name));
        try
        {
            var candidate = await (allowBestEffortFallback && source is HttpLyricsSource httpSource
                ? httpSource.FetchBestEffortAsync(track, timeout.Token)
                : source.FetchAsync(track, timeout.Token)).ConfigureAwait(false);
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
