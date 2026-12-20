namespace NotchMuse.Core;

public sealed record Track(string Title, string Artist, string Album, double Duration,
    bool IsMusicVideo = false, string Platform = "unknown", string? NativeId = null, string? Isrc = null,
    LocalLyricsLookup? LyricsLookup = null)
{
    public bool HasKnownDuration => double.IsFinite(Duration) && Duration > 1.0;
}
public sealed record LocalLyricsLookup(string Title, string Artist);
public sealed record LyricWord(double Start, double End, string Text);
public sealed record LyricLine(double Start, string Text, double? End = null,
    IReadOnlyList<LyricWord>? Words = null, string? Translation = null);
public sealed record LyricDocument(IReadOnlyList<LyricLine> Lines, double Offset = 0, bool? RawBackwardStarts = null)
{
    public TtmlMetadata? Ttml { get; init; }

    internal static bool BackwardStarts(IEnumerable<double> starts)
    {
        var previous = double.NegativeInfinity;
        foreach (var start in starts)
        {
            if (previous - start > .25) return true;
            previous = start;
        }
        return false;
    }

    public bool HasTimingAnomaly
    {
        get
        {
            if (RawBackwardStarts ?? BackwardStarts(Lines.Select(line => line.Start))) return true;
            var sorted = Lines.OrderBy(line => line.Start).ToArray();
            var overlaps = sorted.Zip(sorted.Skip(1)).Count(pair => (pair.First.End ?? pair.First.Start) - pair.Second.Start > .25);
            return overlaps >= 3 && overlaps * 4 >= sorted.Length;
        }
    }

    public IReadOnlyList<LyricLine> Normalized => Lines.Select(l => l with
    {
        Start = l.Start - Offset, End = l.End - Offset,
        Words = l.Words?.Select(w => w with { Start = w.Start - Offset, End = w.End - Offset }).ToArray()
    }).OrderBy(l => l.Start).ToArray();
}
public sealed record TtmlMetadata(string Provider, IReadOnlyDictionary<string, string[]> Fields, double? Duration);
public enum LyricsEvidence
{
    TimedLyrics,
    Instrumental,
    UserContribution,
    PlainLyrics
}

[method: System.Text.Json.Serialization.JsonConstructor]
public sealed record LyricsCandidate(string Provider, string Platform, string? Id,
    string Title, string Artist, string? Album, double Duration, LyricDocument Document,
    int MatcherScore = 0, string? Isrc = null, bool LiveIdentityVerified = false,
    LyricsEvidence Evidence = LyricsEvidence.TimedLyrics)
{
    public LyricsCandidate(string Provider, string Platform, string? Id,
        string Title, string Artist, string? Album, double Duration, LyricDocument Document,
        int MatcherScore, string? Isrc, bool LiveIdentityVerified)
        : this(Provider, Platform, Id, Title, Artist, Album, Duration, Document,
            MatcherScore, Isrc, LiveIdentityVerified, LyricsEvidence.TimedLyrics)
    {
    }
}
public enum DurationSource { PlayerReported, EstimatedFromLyrics, Unknown }

public sealed record SelectionDecision(LyricsCandidate? Winner, string Reason,
    IReadOnlyDictionary<string, string> Rejected, double? EstimatedDuration = null,
    DurationSource DurationSource = DurationSource.Unknown);
public sealed record SourceResult(string Provider, LyricsCandidate? Candidate, string Status,
    string? Error = null, double ElapsedMs = 0);
public interface ILyricsSource
{
    string Name { get; }
    Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken);
}
