using System.Text.RegularExpressions;

namespace NotchMuse.Core;

public static class LyricsSelection
{
    private static readonly string[] Credits =
    [
        "作词", "作曲", "编曲", "制作", "词", "曲", "监制", "出品", "发行",
        "统筹", "企划", "文案", "宣传", "版权", "未经许可",
        "lyrics", "composer", "produced", "written"
    ];

    private static readonly HashSet<string> InstrumentalNotices = new(StringComparer.Ordinal)
    {
        "纯音乐请欣赏", "純音樂請欣賞", "纯音乐无歌词", "純音樂無歌詞",
        "本歌曲为纯音乐请欣赏", "本歌曲為純音樂請欣賞",
        "instrumental", "instrumentalonly", "instrumentalnolyric", "instrumentalnolyrics"
    };

    private static readonly string[] SourcePriority =
    [
        "AMLL", "LRCLIB", "NetEase", "LRCMux", "QQ", "Kugou", "Soda"
    ];

    public static bool IsInstrumentalNotice(string value)
    {
        var normalized = new System.Text.StringBuilder(value.Length);
        foreach (var rune in value.ToLowerInvariant().EnumerateRunes())
            if (System.Text.Rune.IsLetterOrDigit(rune))
                normalized.Append(rune.ToString());
        return InstrumentalNotices.Contains(normalized.ToString());
    }

    private static string? VocalText(string raw, LyricsCandidate candidate)
    {
        var text = TrackMatcher.Normalize(raw);
        if (text.Length == 0 || IsInstrumentalNotice(raw) ||
            Credits.Any(p => text.StartsWith(p, StringComparison.OrdinalIgnoreCase)) ||
            text == TrackMatcher.Normalize(candidate.Title + candidate.Artist) ||
            text == TrackMatcher.Normalize(candidate.Artist + candidate.Title) ||
            Regex.IsMatch(raw, @"^\s*(?:(?:录音|混音|母带|人声|和声|弦乐|音乐录音|音乐工作|插画|吉他|古典吉他|贝斯|鼓|键盘|OP|SP|engineer(?:ing)?|mastering|mixing)\s*[:：]|(?:mixed|mastered|recorded|arranged|performed)\s+by\b)", RegexOptions.IgnoreCase))
            return null;
        return text;
    }

    public static IReadOnlyList<(string Text, double Time)> Anchors(LyricsCandidate c) => c.Document.Normalized
        .Select(l => (Text: VocalText(l.Text, c), Time: l.Start))
        .Where(l => l.Text is { Length: >= 4 })
        .Select(l => (l.Text!, l.Time))
        .ToArray();

    private static double[]? CompleteBodyBoundaryDeltas(LyricsCandidate a, LyricsCandidate b)
    {
        var aa = Anchors(a);
        var bb = Anchors(b);
        if (aa.Count < 5 || bb.Count < 5) return null;
        var textA = string.Concat(aa.Select(x => x.Text));
        var textB = string.Concat(bb.Select(x => x.Text));
        if (textA.Length == 0 || textA != textB) return null;

        static Dictionary<int, double> Boundaries(IReadOnlyList<(string Text, double Time)> lines)
        {
            var d = new Dictionary<int, double>();
            var index = 0;
            foreach (var l in lines)
            {
                d.TryAdd(index, l.Time);
                index += l.Text.Length;
            }
            return d;
        }

        var x = Boundaries(aa);
        var y = Boundaries(bb);
        var common = x.Keys.Intersect(y.Keys).Order().ToArray();
        if (common.Length >= Math.Min(5, Math.Min(aa.Count, bb.Count)) && common[^1] - common[0] >= textA.Length / 2)
            return common.Select(k => Math.Abs(x[k] - y[k])).Order().ToArray();
        return null;
    }

    private static double[] Deltas(LyricsCandidate a, LyricsCandidate b)
    {
        if (CompleteBodyBoundaryDeltas(a, b) is { } bodyDeltas) return bodyDeltas;
        var aa = Anchors(a);
        var bb = Anchors(b);
        var available = bb.ToList();
        var deltas = new List<double>();
        foreach (var l in aa)
        {
            var matches = available.Select((v, i) => (v, i)).Where(x => x.v.Text == l.Text).ToArray();
            if (matches.Length == 0 && l.Text.Length >= 5)
            {
                var prefixes = available.Select((v, i) => (v, i)).Where(x => x.v.Text.Length >= 5 &&
                    (x.v.Text.StartsWith(l.Text, StringComparison.Ordinal) || l.Text.StartsWith(x.v.Text, StringComparison.Ordinal))).ToArray();
                if (prefixes.Length == 1) matches = prefixes;
            }
            if (matches.Length == 0) continue;
            var best = matches.MinBy(x => Math.Abs(x.v.Time - l.Time));
            deltas.Add(Math.Abs(l.Time - best.v.Time));
            available.RemoveAt(best.i);
        }
        return deltas.Order().ToArray();
    }

    private static int RequiredAnchors(LyricsCandidate a, LyricsCandidate b)
    {
        var shorter = Math.Min(Anchors(a).Count, Anchors(b).Count);
        return Math.Max(5, (int)Math.Ceiling(shorter * .35));
    }

    public static bool TimelinesAgree(LyricsCandidate a, LyricsCandidate b, bool allowPrimaryBody = false)
    {
        var deltas = Deltas(a, b);
        var required = CompleteBodyBoundaryDeltas(a, b) is null ? RequiredAnchors(a, b) : Math.Min(5, deltas.Length);
        if (required <= 0 || deltas.Length < required) return allowPrimaryBody && PrimaryBodyAgrees(a, b);
        return deltas[deltas.Length / 2] <= 1.0 && deltas.Count(d => d > 2.0) * 5 <= deltas.Length;
    }

    public static bool TimelinesConflict(LyricsCandidate a, LyricsCandidate b) =>
        Disagreement(a, b) == "timeline_conflict";

    public static string? Disagreement(LyricsCandidate a, LyricsCandidate b)
    {
        var d = Deltas(a, b);
        var aa = Anchors(a);
        var bb = Anchors(b);
        var required = CompleteBodyBoundaryDeltas(a, b) is null ? RequiredAnchors(a, b) : Math.Min(5, d.Length);
        if (required <= 0 || d.Length < required) return "content_ambiguity";
        if (d[d.Length / 2] > 3.0 || d.Count(x => x > 3.0) * 2 > d.Length) return "timeline_conflict";
        if (aa.Count > 0 && bb.Count > 0 && Math.Abs(aa[^1].Time - bb[^1].Time) > 20 &&
            (double)Math.Min(aa.Count, bb.Count) / Math.Max(aa.Count, bb.Count) < .65)
            return "timeline_conflict";
        return null;
    }

    public static string? Rejection(LyricsCandidate c, Track t)
    {
        if (c.Evidence == LyricsEvidence.Instrumental) return "instrumental_recording";
        var lines = c.Document.Normalized;
        if (lines.Count == 0 || !lines.Any(l => !string.IsNullOrWhiteSpace(l.Text))) return "empty";
        var vocalLines = lines.Where(l => VocalText(l.Text, c) is not null).ToArray();
        if (vocalLines.Length == 0) return lines.Any(l => IsInstrumentalNotice(l.Text)) ? "instrumental_notice" : "no_vocal_text";
        if (c.Evidence == LyricsEvidence.PlainLyrics)
        {
            if (vocalLines.Length < 6) return "no_vocal_text";
            if (!double.IsFinite(c.Duration) || c.Duration <= 0) return "source_duration_unknown";
            return RecordingRejection(c, t);
        }
        var first = vocalLines[0];
        if (first.Start <= 8 && HasConflictingCredit(first.Text, c)) return "lyric_credit_artist_mismatch";
        var duration = c.Duration;
        if (!t.HasKnownDuration && (!double.IsFinite(duration) || duration <= 0)) return "source_duration_unknown";
        if (duration >= 120 && lines.Count >= 5 && first.Start <= duration * 0.10 &&
            lines[^1].Start >= duration * 0.88 && lines.Zip(lines.Skip(1)).Any(pair =>
                pair.First.Start <= duration * 0.10 && pair.Second.Start >= duration * 0.88 &&
                pair.Second.Start - pair.First.Start >= duration * 0.72))
            return "edge_only_transcript";
        if (t.HasKnownDuration && t.IsMusicVideo && t.Duration - duration >= 8 && lines[^1].Start > duration + 10)
        {
            var afterAudio = lines.Where(l => l.Start > duration + 5 && VocalText(l.Text, c) is not null).ToArray();
            if (afterAudio.Length >= 2 && afterAudio[^1].Start > duration + 10) return "timeline_exceeds_source_duration";
        }
        var startCeiling = t.HasKnownDuration ? t.Duration + (t.IsMusicVideo ? 15 : 4) : duration + 8;
        var endCeiling = t.HasKnownDuration ? t.Duration + (t.IsMusicVideo ? 20 : 8) : duration + 8;
        if (lines.Any(l => !double.IsFinite(l.Start) || l.Start < -1 || l.Start > startCeiling ||
            l.End is { } end && (!double.IsFinite(end) || end < l.Start || end > endCeiling)))
            return "timeline_out_of_recording";
        return RecordingRejection(c, t);
    }

    private static string? RecordingRejection(LyricsCandidate c, Track t)
    {
        if (TrackMatcher.IdentityRejection(t, c.Title, c.Artist, c.Album, c.Duration) is { } reason) return reason;
        if (c.Provider != "LRCMux" && c.Platform == t.Platform && t.Platform != "netease" && t.NativeId is not null && c.Id is not null &&
            c.Id.Replace("spotify:track:", "", StringComparison.Ordinal) != t.NativeId.Replace("spotify:track:", "", StringComparison.Ordinal)) return "exact_id_mismatch";
        if (c.Provider != "LRCMux" && t.Isrc is not null && c.Isrc is not null && TrackMatcher.Normalize(t.Isrc) != TrackMatcher.Normalize(c.Isrc)) return "isrc_mismatch";
        if (!double.IsFinite(c.Duration) || c.Duration <= 0) return "source_duration_unknown";
        if (!t.HasKnownDuration) return null;
        var allowed = t.IsMusicVideo ? 22 : 5;
        if (t.IsMusicVideo && (IsExplicitLive(t.Title) || IsExplicitLive(c.Title)))
            allowed = t.Duration - c.Duration is >= 8 and <= 22 ? 22 : 5;
        if (Math.Abs(t.Duration - c.Duration) > allowed) return "duration_risk";
        return null;
    }

    public static bool IsExplicitInstrumental(string title, string album = "") =>
        Regex.IsMatch(album, @"(?:[（(]\s*minus[\s-]+one\s+versions?\s*[)）]|[\[【]\s*minus[\s-]+one\s+versions?\s*[\]】])\s*$",
            RegexOptions.IgnoreCase) || Regex.IsMatch(title,
        @"(?:^|[\s(\[（【–—-])(?:karaoke|off[\s-]+vocal|backing\s+track|instrumental)(?:\s+(?:version|mix|edit))?(?:\s+with\s+(?:(?:background|backing)\s+vocals?|bgv))?(?=\s*(?:$|[)\]）】–—-]))|(?:[\(\[（【]\s*|\s+[-–—]\s+)minus[\s-]+one(?:\s+versions?)?(?=\s*(?:$|[)\]）】]))|(?:伴奏(?:版)?(?:\s*[带帶含](?:有)?和[声聲])?|[纯純]音[乐樂](?:版)?)(?=\s*(?:$|[)\]）】–—-]))",
        RegexOptions.IgnoreCase);

    private static bool IsExplicitLive(string title) => Regex.IsMatch(title,
        @"(?:[（(\[【]\s*|\s[-–—]\s*)live\b|\blive\s+(?:at|in|from)\b|(?:现场|現場)(?:版|[)\]）】]|$)",
        RegexOptions.IgnoreCase);

    private static bool HasConflictingCredit(string text, LyricsCandidate candidate)
    {
        var fields = text.Split(" - ");
        if (fields.Length != 2 || TrackMatcher.ParseTitle(fields[1]).Name != TrackMatcher.ParseTitle(candidate.Title).Name)
            return false;
        var credit = TrackMatcher.ArtistGroup(fields[0]);
        var artist = TrackMatcher.ArtistGroup(candidate.Artist);
        return credit.Count > 0 && artist.Count > 0 && !credit.Overlaps(artist);
    }

    private static bool HasOnlyOpeningLyrics(LyricsCandidate candidate)
    {
        var duration = candidate.Duration;
        var openingLimit = Math.Min(duration * 0.47, 150);
        if (duration < 240 || candidate.Document.Normalized.LastOrDefault() is not { } last || last.Start >= openingLimit)
            return false;
        var anchors = Anchors(candidate);
        return anchors.Count >= 8 && anchors[0].Time <= duration * 0.08 && anchors[^1].Time < openingLimit;
    }

    private static bool Independent(LyricsCandidate a, LyricsCandidate b) =>
        a.Evidence == LyricsEvidence.TimedLyrics && b.Evidence == LyricsEvidence.TimedLyrics &&
        a.Provider != b.Provider && a.Provider != "LRCMux" && b.Provider != "LRCMux" &&
        !string.IsNullOrWhiteSpace(a.Platform) && !string.IsNullOrWhiteSpace(b.Platform) && a.Platform != b.Platform;

    private static bool SameRecordingMetadata(LyricsCandidate a, LyricsCandidate b)
    {
        var at = TrackMatcher.ParseTitle(a.Title);
        var bt = TrackMatcher.ParseTitle(b.Title);
        var aa = TrackMatcher.ArtistGroup(a.Artist + "," + string.Join(',', TrackMatcher.Collaborators(a.Title)));
        var ba = TrackMatcher.ArtistGroup(b.Artist + "," + string.Join(',', TrackMatcher.Collaborators(b.Title)));
        return at.Name.Length > 0 && at.Name == bt.Name && at.Versions.SetEquals(bt.Versions) && aa.Count > 0 && aa.SetEquals(ba);
    }

    private static bool PrimaryBodyAgrees(LyricsCandidate a, LyricsCandidate b)
    {
        if (!Independent(a, b) || !double.IsFinite(a.Duration) || !double.IsFinite(b.Duration) ||
            Math.Abs(a.Duration - b.Duration) > 3 || !SameRecordingMetadata(a, b)) return false;

        static (double Time, string Whole, string[] Parts)[] Pieces(LyricsCandidate candidate)
        {
            var pieces = new List<(double, string, string[])>();
            foreach (var line in candidate.Document.Normalized)
            {
                if (VocalText(line.Text, candidate) is not { } whole) continue;
                var split = Regex.Split(line.Text, @"\s+[|/／｜]+\s+|[\r\n]+");
                var parts = split.Length > 1
                    ? split.Select(part => VocalText(part, candidate)).OfType<string>().ToArray() : [];
                pieces.Add((line.Start, whole, parts));
            }
            return pieces.ToArray();
        }

        static IEnumerable<(string Text, int Count)> Options((double Time, string Whole, string[] Parts)[] lines, int i)
        {
            yield return (lines[i].Whole, 1);
            foreach (var part in lines[i].Parts) yield return (part, 1);
            if (i + 1 < lines.Length && lines[i + 1].Time - lines[i].Time <= 8)
                yield return (lines[i].Whole + lines[i + 1].Whole, 2);
        }

        var aa = Pieces(a);
        var bb = Pieces(b);
        var shorter = Math.Min(aa.Length, bb.Length);
        if (shorter < 5) return false;
        int x = 0, y = 0, matchedA = 0, matchedB = 0;
        var distinct = new HashSet<string>(StringComparer.Ordinal);
        var times = new List<double>();
        while (x < aa.Length && y < bb.Length)
        {
            var t = aa[x].Time;
            var u = bb[y].Time;
            if (Math.Abs(t - u) <= 1.25)
            {
                var right = Options(bb, y).ToArray();
                var match = Options(aa, x).Where(item =>
                    item.Text.Length >= 4 && right.Any(peer => peer.Text == item.Text))
                    .OrderByDescending(item => item.Text.Length).FirstOrDefault();
                if (match.Text is not null)
                {
                    var peer = right.First(item => item.Text == match.Text);
                    distinct.Add(match.Text);
                    times.Add(Math.Min(t, u));
                    x += match.Count;
                    y += peer.Count;
                    matchedA += match.Count;
                    matchedB += peer.Count;
                    continue;
                }
            }
            if (t <= u) x++;
            else y++;
        }
        return distinct.Count >= 5 && Math.Min(matchedA, matchedB) * 10 >= shorter * 7 &&
            times[^1] - times[0] >= Math.Min(a.Duration, b.Duration) * 0.40;
    }

    private static bool ConfirmsInstrumental(LyricsCandidate c, Track t) =>
        c.Platform == "netease" &&
        c.Evidence == LyricsEvidence.Instrumental &&
        RecordingRejection(c, t) is null &&
        (Tier(c, t) <= 2 ||
            c.MatcherScore == 100 && Math.Abs(c.Duration - t.Duration) <= 1.0 &&
            (TrackMatcher.AlbumMatches(c.Album, t) || string.IsNullOrWhiteSpace(t.Album)));

    public static LyricsCandidate RepairTrailingOverflow(LyricsCandidate c, Track t)
    {
        if (!t.HasKnownDuration || c.Provider == "LRCMux" || string.IsNullOrEmpty(c.Id) ||
            Rejection(c, t) != "timeline_out_of_recording") return c;
        var lines = c.Document.Normalized;
        var ceiling = t.Duration + (t.IsMusicVideo ? 15 : 4);
        var good = lines.Count(l => l.Start >= -1 && l.Start <= ceiling);
        if (lines.Count < 8 || good * 10 < lines.Count * 9) return c;
        var repaired = lines.Where(l => l.Start <= ceiling).Select(l => l.End is { } end &&
            (!double.IsFinite(end) || end < l.Start || end > t.Duration + (t.IsMusicVideo ? 20 : 8))
            ? l with { End = null, Words = null } : l).ToArray();
        return repaired.Length == 0 ? c : c with { Document = new(repaired, RawBackwardStarts: c.Document.RawBackwardStarts ??
            LyricDocument.BackwardStarts(c.Document.Lines.Select(line => line.Start))) };
    }

    private static bool SamePlatformTitleDerivedAlbum(LyricsCandidate c, Track t)
    {
        if (string.IsNullOrWhiteSpace(c.Album) || string.IsNullOrWhiteSpace(t.Album))
            return false;

        static string StripParens(string value) =>
            Regex.Replace(value, @"[\(\[（【][^\)\]\）\】]*[\)\]）】]", "");

        var candidateStem = TrackMatcher.Normalize(StripParens(c.Album));
        var albumStem = TrackMatcher.Normalize(StripParens(t.Album));
        var titleStem = TrackMatcher.Normalize(StripParens(t.Title));

        return candidateStem.Length >= 2 &&
            (candidateStem == albumStem || candidateStem == titleStem);
    }

    private static int Tier(LyricsCandidate c, Track t)
    {
        if (c.Provider == "LRCMux") return 4;
        if (t.Platform == "kugou" && c is { Provider: "Kugou", Platform: "kugou", LiveIdentityVerified: true,
            Evidence: LyricsEvidence.TimedLyrics, Document.HasTimingAnomaly: false }) return 1;
        if (c.Platform == t.Platform && !string.IsNullOrEmpty(c.Id) && !string.IsNullOrEmpty(t.NativeId) &&
            c.Id.Replace("spotify:track:", "", StringComparison.Ordinal) == t.NativeId.Replace("spotify:track:", "", StringComparison.Ordinal) &&
            (t.Platform != "netease" || c.LiveIdentityVerified || c.Provider == "AMLL")) return 1;
        if (!string.IsNullOrEmpty(c.Isrc) && !string.IsNullOrEmpty(t.Isrc) &&
            TrackMatcher.Normalize(c.Isrc) == TrackMatcher.Normalize(t.Isrc)) return 2;
        if (TrackMatcher.AlbumMatches(c.Album, t)) return 3;
        if (string.IsNullOrWhiteSpace(t.Album) && c.Platform == t.Platform && !string.IsNullOrEmpty(c.Id)) return 3;
        return 4;
    }

    private static bool StrongMetadata(LyricsCandidate c, Track t)
    {
        if (c.Provider == "LRCMux" || string.IsNullOrEmpty(c.Id) || !TrackMatcher.AlbumMatches(c.Album, t)) return false;
        var a = Anchors(c);
        return a.Count >= 5 && a[^1].Time >= t.Duration * 0.6 && a[^1].Time - a[0].Time >= t.Duration * 0.5;
    }

    private static bool HasFullVocalSpan(LyricsCandidate c, double duration)
    {
        var a = Anchors(c);
        return a.Count >= 12 && a[^1].Time >= duration * 0.55 && a[^1].Time - a[0].Time >= duration * 0.45;
    }

    public static int Confidence(LyricsCandidate candidate, IEnumerable<LyricsCandidate> among, Track track)
    {
        if (Rejection(candidate, track) is not null) return 0;
        if (Tier(candidate, track) < 3) return 100;
        var independent = among.Any(peer => Independent(candidate, peer) &&
            Rejection(peer, track) is null && TimelinesAgree(candidate, peer));
        return 80 + (TrackMatcher.AlbumMatches(candidate.Album, track) ? 10 : 0) + (independent ? 10 : 0);
    }

    public static int SourceRank(string provider)
    {
        var idx = Array.IndexOf(SourcePriority, provider);
        return idx >= 0 ? idx : 100;
    }

    private static double? VideoAudioConsensus(IReadOnlyList<LyricsCandidate> valid,
        IReadOnlyList<LyricsCandidate> original, Track track, bool preferShorter = false)
    {
        if (!track.IsMusicVideo || track.Platform != "youtube" || !string.IsNullOrEmpty(track.NativeId) ||
            !string.IsNullOrEmpty(track.Isrc) || original.Any(c => c.Evidence == LyricsEvidence.Instrumental) ||
            TrackMatcher.ParseTitle(track.Title + " " + track.Album).Versions.Count != 0) return null;
        var evidence = valid.Where(candidate =>
        {
            var difference = track.Duration - candidate.Duration;
            if (candidate.Evidence != LyricsEvidence.TimedLyrics || string.IsNullOrWhiteSpace(candidate.Platform) ||
                string.IsNullOrWhiteSpace(candidate.Id) || !(Math.Abs(difference) <= 5 || difference is >= 8 and <= 22) ||
                TrackMatcher.ParseTitle(candidate.Title + " " + candidate.Album).Versions.Count != 0) return false;
            var anchors = Anchors(candidate);
            return anchors.Count >= 8 && anchors[^1].Time <= candidate.Duration + 4 &&
                anchors[^1].Time - anchors[0].Time >= candidate.Duration * 0.45;
        }).ToArray();
        var corroborated = new List<double>();
        var shorter = new List<double>();
        for (var i = 0; i < evidence.Length; i++)
        for (var j = i + 1; j < evidence.Length; j++)
        {
            var a = evidence[i];
            var b = evidence[j];
            if (a.Provider == b.Provider || a.Platform == b.Platform || a.Provider == "LRCMux" && b.Provider == "LRCMux") continue;
            if (preferShorter && SameRecordingMetadata(a, b))
            {
                var (first, second) = a.Duration <= b.Duration ? (a, b) : (b, a);
                var (lo, hi) = (first.Duration, second.Duration);
                if (track.Duration - lo is >= 10 and <= 20)
                {
                    if (hi - lo <= 3 && track.Duration - hi is >= 10 and <= 20 &&
                        TimelinesAgree(first, second) && Disagreement(first, second) is null)
                    {
                        shorter.Add(lo);
                        shorter.Add(hi);
                    }
                    else if (hi - lo >= 8 && Math.Abs(track.Duration - hi) <= 5 &&
                        Independent(first, second) && ProvesShorterVocalBody(first, second, lo))
                        shorter.Add(lo);
                }
                continue;
            }
            if (preferShorter || Math.Abs(a.Duration - b.Duration) > 3 || !TimelinesAgree(a, b)) continue;
            corroborated.Add(a.Duration);
            corroborated.Add(b.Duration);
        }
        var durations = preferShorter ? shorter : corroborated;
        if (durations.Count == 0) return null;
        var minimum = durations.Min();
        var maximum = durations.Max();
        return maximum - minimum <= 3 ? (maximum + minimum) / 2 : null;
    }

    private static bool ProvesShorterVocalBody(LyricsCandidate a, LyricsCandidate b, double duration)
    {
        var at = Anchors(a);
        var bt = Anchors(b);
        if (at.Count == 0 || bt.Count == 0 || Math.Abs(at[^1].Time - bt[^1].Time) > 4 ||
            Math.Min(at[^1].Time, bt[^1].Time) < duration * 0.55 ||
            Math.Max(at[^1].Time, bt[^1].Time) > duration + 4) return false;
        var shifts = Deltas(a, b);
        return shifts.Length >= 10 && shifts.Length * 10 >= Math.Min(at.Count, bt.Count) * 7 &&
            shifts[shifts.Length / 2] <= 1 && shifts.Count(value => value > 2) * 5 <= shifts.Length;
    }

    public static SelectionDecision Select(IEnumerable<LyricsCandidate> candidates, Track track)
    {
        var decision = Select(candidates, track, favorBrowserAudio: true);
        return track.HasKnownDuration ? decision with { DurationSource = DurationSource.PlayerReported } : decision;
    }

    private static SelectionDecision SelectWithoutDuration(List<LyricsCandidate> valid, Track track,
        Dictionary<string, string> rejected)
    {
        var plain = valid.Where(c => c.Evidence == LyricsEvidence.PlainLyrics).ToArray();
        valid = valid.Where(c => c.Evidence != LyricsEvidence.PlainLyrics).ToList();

        SelectionDecision PlainFallback(SelectionDecision timedDecision)
        {
            if (timedDecision.Winner is not null || timedDecision.Reason == "instrumental_recording")
                return timedDecision;

            var plainWinner = plain
                .Where(c => Rejection(c, track) is null && c.MatcherScore >= 82)
                .OrderBy(c => Tier(c, track))
                .ThenByDescending(c => c.Platform == track.Platform)
                .ThenByDescending(c => c.MatcherScore)
                .ThenBy(c => SourceRank(c.Provider))
                .FirstOrDefault();

            return plainWinner is null
                ? timedDecision
                : new(plainWinner, "selected", rejected, plainWinner.Duration, DurationSource.EstimatedFromLyrics);
        }

        var trusted = valid.Where(c => Tier(c, track) <= 2 ||
            (c.LiveIdentityVerified && c.Platform == track.Platform && (c.Provider is "NetEase" or "Soda" || c is { Provider: "Kugou", Platform: "kugou" }))).ToArray();
        if (trusted.Length > 0)
        {
            var tier = trusted.Min(c => Tier(c, track));
            var exact = trusted.Where(c => Tier(c, track) == tier).ToArray();
            if (exact.Any(a => exact.Any(b => a != b &&
                (Math.Abs(a.Duration - b.Duration) > 3 || TimelinesConflict(a, b)))))
                return PlainFallback(new(null, "unknown_duration_ambiguous", rejected));
            return PlainFallback(Selected(exact));
        }

        var bound = valid.Where(c => TrackMatcher.AlbumMatches(c.Album, track)).ToArray();
        var pool = bound.Length == 0 ? valid.ToArray() : valid.Where(c =>
            TrackMatcher.AlbumMatches(c.Album, track) || bound.All(b => Math.Abs(b.Duration - c.Duration) <= 3)).ToArray();
        if (pool.Length == 0) return PlainFallback(new(null, "unknown_duration_unverified", rejected));

        bool Corroborates(LyricsCandidate a, LyricsCandidate b) =>
            a != b && Math.Abs(a.Duration - b.Duration) <= 3 &&
            Independent(a, b) && TimelinesAgree(a, b) && Disagreement(a, b) is null;

        var consensusClusters = new List<LyricsCandidate[]>();
        foreach (var seed in pool)
        {
            var cluster = pool.Where(candidate => candidate == seed || Corroborates(seed, candidate)).ToArray();
            cluster = cluster.Where(candidate => cluster.All(peer => candidate == peer || Corroborates(candidate, peer))).ToArray();
            if (cluster.Length >= 2)
                consensusClusters.Add(cluster);
        }

        var distinctClusters = consensusClusters
            .GroupBy(cluster => string.Join('\u001f', cluster.Select(candidate => candidate.Provider).Order(StringComparer.Ordinal)),
                StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderByDescending(cluster => cluster.Length)
            .ToArray();
        if (distinctClusters.Length > 0 &&
            (distinctClusters.Length == 1 || distinctClusters[0].Length > distinctClusters[1].Length))
            return PlainFallback(Selected(distinctClusters[0]));

        if (pool.Max(c => c.Duration) - pool.Min(c => c.Duration) > 3)
            return PlainFallback(new(null, "unknown_duration_ambiguous", rejected));

        var conflicting = pool.Any(a => pool.Any(b => a != b && Disagreement(a, b) is not null));
        if (conflicting) return PlainFallback(new(null, "unknown_duration_ambiguous", rejected));
        var corroborated = pool.Where(a => pool.Any(b => Corroborates(a, b))).ToArray();
        if (corroborated.Length > 0) return PlainFallback(Selected(corroborated));
        var fullSpan = pool.Where(c => c.Platform == track.Platform && track.Platform != "unknown" &&
            c.Provider != "LRCMux" && c.Evidence == LyricsEvidence.TimedLyrics && c.MatcherScore >= 85 &&
            (string.IsNullOrWhiteSpace(track.Album) || TrackMatcher.AlbumMatches(c.Album, track) ||
             SamePlatformTitleDerivedAlbum(c, track)) &&
            HasFullVocalSpan(c, c.Duration)).ToArray();
        return PlainFallback(fullSpan.Length > 0 ? Selected(fullSpan) : new(null, "unknown_duration_unverified", rejected));

        SelectionDecision Selected(IEnumerable<LyricsCandidate> eligible)
        {
            var winner = eligible.OrderBy(c => Tier(c, track))
                .ThenByDescending(c => c.Platform == track.Platform)
                .ThenBy(c => c.Document.HasTimingAnomaly)
                .ThenByDescending(c => c.MatcherScore)
                .ThenByDescending(c => c.Document.Lines.Sum(line => line.Words?.Count ?? 0))
                .ThenBy(c => SourceRank(c.Provider))
                .First();
            return new(winner, "selected", rejected, winner.Duration, DurationSource.EstimatedFromLyrics);
        }
    }

    private static SelectionDecision Select(IEnumerable<LyricsCandidate> candidates, Track track, bool favorBrowserAudio)
    {
        if (IsExplicitInstrumental(track.Title, track.Album))
            return new(null, "instrumental_recording", candidates.Select(c => c.Provider).Distinct()
                .ToDictionary(provider => provider, _ => "instrumental_recording"));
        var repaired = candidates.Select(c => RepairTrailingOverflow(c, track)).ToArray();
        var rejected = new Dictionary<string, string>();
        var instrumentalTier = repaired.Where(c => ConfirmsInstrumental(c, track))
            .Select(c => Tier(c, track)).DefaultIfEmpty(int.MaxValue).Min();

        var valid = new List<LyricsCandidate>();
        foreach (var c in repaired)
        {
            if (Rejection(c, track) is { } reason) rejected[c.Provider] = reason;
            else valid.Add(c);
        }
        if (IsExplicitLive(track.Title) && track.IsMusicVideo)
        {
            var resolverDuration = repaired.Where(c => c.Provider == "LRCMux" && c.Duration is > 0 &&
                    track.Duration - c.Duration is >= 8 and <= 22)
                .Select(c => (double?)c.Duration).FirstOrDefault();
            if (resolverDuration is { } resolver)
            {
                valid.RemoveAll(c =>
                {
                    if (Tier(c, track) <= 2 || c.Provider == "LRCMux" || c.Duration <= 0 ||
                        Math.Abs(track.Duration - c.Duration) > 5 || Math.Abs(c.Duration - resolver) <= 8) return false;
                    rejected[c.Provider] = "live_edition_duration_outlier";
                    return true;
                });
            }
        }
        var incompleteEvidencePool = valid.ToArray();
        valid.RemoveAll(c =>
        {
            if (c.Evidence == LyricsEvidence.PlainLyrics || Tier(c, track) <= 2 || TrackMatcher.AlbumMatches(c.Album, track) || !HasOnlyOpeningLyrics(c) ||
                incompleteEvidencePool.Any(peer => Independent(c, peer) && TimelinesAgree(c, peer))) return false;
            rejected[c.Provider] = "unverified_partial_lyrics";
            return true;
        });

        // Community UGC lyrics (e.g. Kugou product_from=ugc) require independent direct timed corroboration
        var directEvidence = valid.Where(c => c.Provider != "LRCMux" &&
            c.Evidence == LyricsEvidence.TimedLyrics && !string.IsNullOrWhiteSpace(c.Platform)).ToArray();
        valid.RemoveAll(c =>
        {
            if (c.Evidence != LyricsEvidence.UserContribution) return false;
            var corroboratedByDirect = directEvidence.Any(o =>
                o.Provider != c.Provider && o.Platform != c.Platform &&
                TimelinesAgree(c, o) && Disagreement(c, o) is null);
            if (corroboratedByDirect) return false;
            rejected[c.Provider] = "unverified_user_contribution";
            return true;
        });

        // NetEase pureMusic negative evidence vetoes unless a stronger-tier verified vocal candidate exists
        if (instrumentalTier != int.MaxValue && !valid.Any(c => Tier(c, track) < instrumentalTier))
        {
            foreach (var c in repaired) rejected[c.Provider] = "instrumental_recording";
            return new(null, "instrumental_recording", rejected);
        }

        if (!track.HasKnownDuration) return SelectWithoutDuration(valid, track, rejected);

        var plainCandidates = valid.Where(c => c.Evidence == LyricsEvidence.PlainLyrics).ToArray();
        valid.RemoveAll(c => c.Evidence == LyricsEvidence.PlainLyrics);

        SelectionDecision SelectPlainFallback(SelectionDecision timedDecision)
        {
            if (timedDecision.Winner is not null || timedDecision.Reason == "instrumental_recording")
                return timedDecision;

            var plainWinner = plainCandidates
                .Where(c => Rejection(c, track) is null && c.MatcherScore >= 82)
                .OrderBy(c => Tier(c, track))
                .ThenByDescending(c => c.Platform == track.Platform)
                .ThenByDescending(c => c.MatcherScore)
                .ThenBy(c => SourceRank(c.Provider))
                .FirstOrDefault();

            return plainWinner is null
                ? timedDecision
                : new(plainWinner, "selected", rejected, null, DurationSource.PlayerReported);
        }

        if (favorBrowserAudio && VideoAudioConsensus(valid, repaired, track, preferShorter: true) is { } preferredDuration)
        {
            var audio = valid.Where(candidate => Math.Abs(candidate.Duration - preferredDuration) <= 5).ToArray();
            if (audio.Length < valid.Count)
            {
                var narrower = Select(audio, track, favorBrowserAudio: false);
                if (narrower.Winner is not null)
                {
                    foreach (var candidate in valid.Except(audio)) rejected[candidate.Provider] = "video_duration_outlier";
                    foreach (var (provider, reason) in narrower.Rejected) rejected[provider] = reason;
                    return narrower with { Rejected = rejected };
                }
            }
        }
        if (VideoAudioConsensus(valid, repaired, track) is { } audioDuration)
        {
            valid.RemoveAll(candidate =>
            {
                if (Math.Abs(candidate.Duration - audioDuration) <= 5) return false;
                rejected[candidate.Provider] = "video_duration_outlier";
                return true;
            });
        }

        var direct = valid.Where(c => c.Provider != "LRCMux").ToArray();
        var trackHasNoAlbum = string.IsNullOrWhiteSpace(track.Album);

        bool ResolverSolo(LyricsCandidate c)
        {
            var a = Anchors(c);
            return direct.Length == 0 &&
                   (trackHasNoAlbum ? !string.IsNullOrWhiteSpace(c.Id) : TrackMatcher.AlbumMatches(c.Album, track)) &&
                   a.Count >= 10 && a[^1].Time >= track.Duration * 0.5 && a[^1].Time - a[0].Time >= track.Duration * 0.45;
        }

        // Step 1: Filter uncorroborated LRCMux
        var afterResolverGate = valid.Where(c =>
        {
            if (c.Provider != "LRCMux") return true;
            var backedByDirect = direct.Any(o => TimelinesAgree(c, o));
            if (backedByDirect || ResolverSolo(c)) return true;
            rejected[c.Provider] = "resolver_metadata_unverified";
            return false;
        }).ToList();

        // Step 2: Mac Build 97 Tier-4 corroboration & controlled fallback rules
        var boundTier3 = afterResolverGate.Where(c => Tier(c, track) == 3 && c.Provider != "LRCMux").ToArray();
        var eligible = new List<(LyricsCandidate Candidate, int EffectiveTier)>();

        foreach (var c in afterResolverGate)
        {
            var tier = Tier(c, track);
            if (tier < 4)
            {
                eligible.Add((c, tier));
                continue;
            }

            var compatibleWithBound = !boundTier3.Any(b => Disagreement(c, b) == "timeline_conflict");
            var anchors = Anchors(c);
            var hasTimelineConflict = afterResolverGate.Any(o =>
                o.Provider != c.Provider && o.Provider != "LRCMux" && Disagreement(c, o) == "timeline_conflict");

            var independentPeer = afterResolverGate.Any(o =>
                o.Provider != c.Provider &&
                o.Platform != c.Platform &&
                TimelinesAgree(c, o) &&
                (c.Provider != "LRCMux" || o.Provider != "LRCMux"));

            var singleDirectEmptyAlbumFallback = trackHasNoAlbum &&
                boundTier3.Length == 0 &&
                c.Provider != "LRCMux" &&
                c.MatcherScore >= 85 &&
                anchors.Count >= 5 &&
                !hasTimelineConflict;

            var fullSongExactDirectFallback = boundTier3.Length == 0 &&
                c.Provider != "LRCMux" &&
                c.MatcherScore >= 96 &&
                HasFullVocalSpan(c, track.Duration) &&
                !hasTimelineConflict;

            var corroborated = compatibleWithBound && (
                independentPeer ||
                singleDirectEmptyAlbumFallback ||
                fullSongExactDirectFallback ||
                (c.Provider == "LRCMux" && ResolverSolo(c)));

            if (corroborated)
            {
                eligible.Add((c, 3));
            }
            else
            {
                rejected[c.Provider] = hasTimelineConflict ? "timeline_conflict" : "identity_ambiguous";
            }
        }

        if (eligible.Count == 0) return SelectPlainFallback(new(null, "no_verified_candidate", rejected));

        // Step 3: Conflict & clique consensus resolution (Mac LyricsSelection.swift parity)
        var bestTier = eligible.Min(x => x.EffectiveTier);
        if (bestTier < 3)
        {
            var trusted = eligible.Where(x => x.EffectiveTier == bestTier).ToList();
            if (trusted.Any(a => trusted.Any(b => a.Candidate.Provider != b.Candidate.Provider && TimelinesConflict(a.Candidate, b.Candidate))))
            {
                foreach (var item in eligible) rejected[item.Candidate.Provider] = "trusted_timeline_conflict";
                return SelectPlainFallback(new(null, "timeline_conflict", rejected));
            }
            eligible = trusted;
        }
        else if (eligible.Count > 1)
        {
            var hasAnyDisagreement = false;
            var hasAnyTimelineConflict = false;
            for (var i = 0; i < eligible.Count; i++)
            {
                for (var j = i + 1; j < eligible.Count; j++)
                {
                    var dis = Disagreement(eligible[i].Candidate, eligible[j].Candidate);
                    if (dis is not null)
                    {
                        hasAnyDisagreement = true;
                        if (dis == "timeline_conflict") hasAnyTimelineConflict = true;
                    }
                }
            }

            if (hasAnyDisagreement)
            {
                // Priority A: Non-conflicting album-bound direct Tier-3 candidates with strong metadata beat release-unbound Tier-4 outliers
                var bound = eligible.Where(x => Tier(x.Candidate, track) == 3 && x.Candidate.Provider != "LRCMux").ToList();
                var boundConflicts = bound.Any(a => bound.Any(b => a.Candidate.Provider != b.Candidate.Provider && TimelinesConflict(a.Candidate, b.Candidate)));
                if (bound.Count > 0 && !boundConflicts && bound.Any(x => StrongMetadata(x.Candidate, track)))
                {
                    foreach (var item in eligible.Where(x => Tier(x.Candidate, track) == 4))
                        rejected[item.Candidate.Provider] = "lower_confidence_content_conflict";
                    eligible = bound;
                }
                else
                {
                    // Priority B: Largest mutually-agreeing clique of >=2 independent direct providers beats uncorroborated outliers!
                    var cliquePool = eligible.Where(x => x.Candidate.Provider != "LRCMux").ToList();
                    List<(LyricsCandidate Candidate, int EffectiveTier)> FindClique(bool allowPrimaryBody)
                    {
                        var best = new List<(LyricsCandidate Candidate, int EffectiveTier)>();
                        foreach (var seed in cliquePool)
                        {
                            var clique = new List<(LyricsCandidate Candidate, int EffectiveTier)> { seed };
                            foreach (var other in cliquePool.Where(o => o.Candidate.Provider != seed.Candidate.Provider))
                            {
                                var agreesWithAll = clique.All(member =>
                                    member.Candidate.Platform != other.Candidate.Platform &&
                                    ((TimelinesAgree(member.Candidate, other.Candidate) &&
                                      Disagreement(member.Candidate, other.Candidate) is null) ||
                                     (allowPrimaryBody && TimelinesAgree(member.Candidate, other.Candidate, allowPrimaryBody: true))));
                                if (agreesWithAll) clique.Add(other);
                            }
                            if (clique.Count > best.Count) best = clique;
                        }
                        return best;
                    }
                    var bestClique = FindClique(allowPrimaryBody: false);
                    if (bestClique.Count < 2 && !hasAnyTimelineConflict)
                        bestClique = FindClique(allowPrimaryBody: true);

                    if (bestClique.Count >= 2)
                    {
                        var kept = bestClique.Select(x => x.Candidate.Provider).ToHashSet(StringComparer.Ordinal);
                        foreach (var item in eligible.Where(x => !kept.Contains(x.Candidate.Provider)))
                            rejected[item.Candidate.Provider] = "uncorroborated_content_outlier";
                        eligible = bestClique;
                    }
                    else if (!hasAnyTimelineConflict)
                    {
                        foreach (var item in eligible) rejected[item.Candidate.Provider] = "unresolved_content_ambiguity";
                        return SelectPlainFallback(new(null, "content_ambiguity", rejected));
                    }
                    else
                    {
                        foreach (var item in eligible) rejected[item.Candidate.Provider] = "timeline_conflict";
                        return SelectPlainFallback(new(null, "timeline_conflict", rejected));
                    }
                }
            }
        }

        var confidencePool = eligible.Select(x => x.Candidate).ToArray();
        var ranked = eligible
            .OrderBy(x => x.EffectiveTier)
            .ThenByDescending(x => track.Platform == "soda" && x.Candidate is { Provider: "Soda", Platform: "soda", MatcherScore: >= 82 }
                && !x.Candidate.Document.HasTimingAnomaly && x.Candidate.Document.Lines.Any(line => line.Words is { Count: > 0 }))
            .ThenByDescending(x => x.Candidate.Platform == track.Platform)
            .ThenByDescending(x => track.Platform == "spotify" ? Confidence(x.Candidate, confidencePool, track) : 0)
            .ThenByDescending(x => track.IsMusicVideo && track.Platform == "youtube" && x.EffectiveTier >= 3 &&
                TrackMatcher.ArtistGroup(x.Candidate.Artist + "," + string.Join(',', TrackMatcher.Collaborators(x.Candidate.Title)))
                    .SetEquals(TrackMatcher.ArtistGroup(track.Artist + "," + string.Join(',', TrackMatcher.Collaborators(track.Title)))))
            .ThenByDescending(x => x.Candidate.Document.Lines.Sum(l => l.Words?.Count ?? 0))
            .ThenByDescending(x => x.Candidate.MatcherScore)
            .ThenBy(x => SourceRank(x.Candidate.Provider))
            .ToArray();
        var top = ranked[0];
        var winner = top.Candidate;
        if (winner.Document.HasTimingAnomaly)
        {
            var clean = ranked.Skip(1).FirstOrDefault(peer =>
                peer.EffectiveTier == top.EffectiveTier && !peer.Candidate.Document.HasTimingAnomaly &&
                (SameRecordingTimeline(top.Candidate, peer.Candidate) ||
                 CorroboratedTimingFallback(top.Candidate, peer.Candidate, ranked
                     .Where(item => item.EffectiveTier == peer.EffectiveTier).Select(item => item.Candidate)))).Candidate;
            if (clean is not null)
            {
                rejected[winner.Provider] = "timeline_order_or_overlap";
                winner = clean;
            }
        }
        if (winner.Provider is not ("AMLL" or "Soda"))
        {
            var amll = ranked.FirstOrDefault(peer => peer.Candidate.Provider == "AMLL" &&
                peer.EffectiveTier == top.EffectiveTier && !peer.Candidate.Document.HasTimingAnomaly &&
                SameRecordingTimeline(peer.Candidate, winner) && ImprovesPresentation(peer.Candidate.Document, winner.Document)).Candidate;
            if (amll is not null) winner = amll;
        }
        foreach (var candidate in repaired)
        {
            if (candidate.Provider != winner.Provider)
                rejected.TryAdd(candidate.Provider, "lower_rank");
        }
        return new(winner, "selected", rejected);
    }

    private static bool SameRecordingTimeline(LyricsCandidate a, LyricsCandidate b)
    {
        var title = TrackMatcher.ParseTitle(a.Title);
        var other = TrackMatcher.ParseTitle(b.Title);
        var artists = TrackMatcher.ArtistGroup(a.Artist + "," + string.Join(',', TrackMatcher.Collaborators(a.Title)));
        return title.Name == other.Name && title.Versions.SetEquals(other.Versions) &&
            artists.Count > 0 && artists.SetEquals(TrackMatcher.ArtistGroup(b.Artist + "," + string.Join(',', TrackMatcher.Collaborators(b.Title)))) &&
            a.Duration > 0 && b.Duration > 0 && Math.Abs(a.Duration - b.Duration) <= 3 &&
            TimelinesAgree(a, b) && Disagreement(a, b) is null;
    }

    private static bool CorroboratedTimingFallback(LyricsCandidate damaged, LyricsCandidate clean,
        IEnumerable<LyricsCandidate> candidates)
    {
        if (!Independent(damaged, clean) || !SameRecordingMetadata(damaged, clean) ||
            damaged.Duration <= 0 || clean.Duration <= 0 || Math.Abs(damaged.Duration - clean.Duration) > 3 ||
            string.IsNullOrWhiteSpace(damaged.Album) || string.IsNullOrWhiteSpace(clean.Album) ||
            !string.Equals(damaged.Album.Trim(), clean.Album.Trim(), StringComparison.Ordinal) ||
            TimingFidelity(clean.Document) < TimingFidelity(damaged.Document)) return false;

        return candidates.Any(peer => Independent(damaged, peer) && Independent(clean, peer) &&
            !peer.Document.HasTimingAnomaly && SameRecordingTimeline(clean, peer));
    }

    private static int TimingFidelity(LyricDocument document)
    {
        if (document.Lines.All(line => line.Words is { Count: > 0 })) return 3;
        if (document.Lines.All(line => line.End.HasValue)) return 2;
        return 0;
    }

    private static bool ImprovesPresentation(LyricDocument incoming, LyricDocument current)
    {
        var fidelity = TimingFidelity(incoming);
        var currentFidelity = TimingFidelity(current);
        return fidelity > currentFidelity || (fidelity == currentFidelity &&
            incoming.Lines.Count(line => line.Translation is not null) > current.Lines.Count(line => line.Translation is not null));
    }
}
