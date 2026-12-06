using System.Text.RegularExpressions;

namespace NotchMuse.Core;

public static class BestEffortLyricsMatcher
{
    public static int Score(Track track, string title, string artist, string? album, double duration)
    {
        if (string.IsNullOrWhiteSpace(title) || LyricsSelection.IsExplicitInstrumental(track.Title) ||
            LyricsSelection.IsInstrumentalNotice(title))
            return 0;

        var expectedTitle = TrackMatcher.ParseTitle(track.Title).Name;
        var candidateTitle = TrackMatcher.ParseTitle(title).Name;
        var expectedArtists = TrackMatcher.ArtistGroup(track.Artist);
        var candidateArtists = TrackMatcher.ArtistGroup(artist);
        var artistScore = expectedArtists.Count == 0 || candidateArtists.Count == 0 ? 0
            : (expectedArtists.Sum(a => candidateArtists.Max(b => Similarity(a, b))) +
               candidateArtists.Sum(b => expectedArtists.Max(a => Similarity(a, b)))) /
              (expectedArtists.Count + candidateArtists.Count);
        var weight = 0.70;
        var score = 0.35 * Similarity(expectedTitle, candidateTitle) + 0.35 * artistScore;
        if (!string.IsNullOrWhiteSpace(track.Album) && !string.IsNullOrWhiteSpace(album))
        {
            score += 0.10 * Similarity(TrackMatcher.Normalize(track.Album), TrackMatcher.Normalize(album));
            weight += 0.10;
        }
        if (!track.EstimatedTimeline && double.IsFinite(track.Duration) && track.Duration > 0 &&
            double.IsFinite(duration) && duration > 0)
        {
            var delta = Math.Abs(track.Duration - duration);
            score += 0.20 * (delta <= 2 ? 1 : delta <= 5 ? 0.85 : 0.85 * Math.Max(0, (15 - delta) / 10));
            weight += 0.20;
        }

        var penalty = Versions(track.Title).SetEquals(Versions(title)) ? 0 : 25;
        return Math.Clamp((int)Math.Round(100 * score / weight) - penalty, 0, 100);
    }

    public static int Score(Track track, LyricsCandidate candidate, bool requireLyrics = false)
    {
        if (requireLyrics && (candidate.Evidence == LyricsEvidence.Instrumental ||
            !candidate.Document.Lines.Any(line => !string.IsNullOrWhiteSpace(line.Text) &&
                !LyricsSelection.IsInstrumentalNotice(line.Text))))
            return 0;
        return Score(track, candidate.Title, candidate.Artist, candidate.Album, candidate.Duration);
    }

    public static LyricsCandidate? SelectBest(Track track, IEnumerable<LyricsCandidate> candidates,
        int minScore = 60, bool requireLyrics = true) =>
        candidates.Select(c => (Candidate: c, Score: Score(track, c, requireLyrics)))
            .Where(item => item.Score > 0 && item.Score >= minScore)
            .OrderByDescending(item => item.Score)
            .Select(item => item.Candidate)
            .FirstOrDefault();

    private static HashSet<string> Versions(string title) =>
        Regex.Matches(title, @"\b(?:live|cover|remix|instrumental|dj)\b|(?:[现現]场|現場|翻唱|伴奏|混音)",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            .Select(m => m.Value.ToLowerInvariant() switch
            {
                "现场" or "現场" or "現場" => "live",
                "翻唱" => "cover",
                "伴奏" => "instrumental",
                "混音" => "remix",
                var version => version
            }).ToHashSet(StringComparer.Ordinal);

    private static double Similarity(string first, string second)
    {
        if (first.Length == 0 || second.Length == 0) return 0;
        if (first == second) return 1;

        var range = Math.Max(0, Math.Max(first.Length, second.Length) / 2 - 1);
        var firstMatches = new bool[first.Length];
        var secondMatches = new bool[second.Length];
        var matches = 0;
        for (var i = 0; i < first.Length; i++)
        {
            for (var j = Math.Max(0, i - range); j < Math.Min(second.Length, i + range + 1); j++)
            {
                if (secondMatches[j] || first[i] != second[j]) continue;
                firstMatches[i] = secondMatches[j] = true;
                matches++;
                break;
            }
        }

        var firstOrder = first.Where((_, i) => firstMatches[i]);
        var secondOrder = second.Where((_, i) => secondMatches[i]);
        var transpositions = firstOrder.Zip(secondOrder).Count(pair => pair.First != pair.Second) / 2.0;
        var jaro = matches == 0 ? 0 : (matches / (double)first.Length + matches / (double)second.Length +
            (matches - transpositions) / matches) / 3;
        var prefix = first.Zip(second).Take(4).TakeWhile(pair => pair.First == pair.Second).Count();
        var winkler = jaro > 0.7 ? jaro + prefix * 0.1 * (1 - jaro) : jaro;

        var shorter = first.Length <= second.Length ? first : second;
        var longer = first.Length <= second.Length ? second : first;
        var containment = shorter.Length >= 2 && longer.Contains(shorter, StringComparison.Ordinal)
            ? 0.7 + 0.25 * shorter.Length / longer.Length : 0;
        return Math.Max(winkler, containment);
    }
}
