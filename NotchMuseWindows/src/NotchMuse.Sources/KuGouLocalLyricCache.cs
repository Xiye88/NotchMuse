using System.Text;
using System.Text.RegularExpressions;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed class KuGouLocalLyricCache
{
    private const int MaxBytes = 2 * 1024 * 1024;
    private static readonly Regex Suffix = new(@"-(?<hash>[a-fA-F0-9]{32})-[0-9]+-[0-9]{8}$");
    private readonly Lazy<string[]> directories;

    public KuGouLocalLyricCache(string? iniPath = null, IEnumerable<string>? lyricDirectories = null)
    {
        directories = new(() => lyricDirectories?.ToArray() ?? ReadDirectories(iniPath ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KuGou8", "kugou.ini")));
    }

    private static bool Unreadable(Exception e) => e is IOException or UnauthorizedAccessException
        or ArgumentException or NotSupportedException or InvalidDataException or FormatException or OverflowException;

    private static string[] ReadDirectories(string path)
    {
        var fallback = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KuGou8", "Lyric");
        string[] fallbackDirectories = Path.IsPathFullyQualified(fallback) ? [fallback] : [];

        try
        {
            if (!path.EndsWith(".ini", StringComparison.OrdinalIgnoreCase)) return fallbackDirectories;
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length > MaxBytes) return fallbackDirectories;
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            string text;
            try { text = new UTF8Encoding(false, true).GetString(bytes); }
            catch (DecoderFallbackException)
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                text = Encoding.GetEncoding(936).GetString(bytes);
            }
            var found = text.TrimStart('\uFEFF').Split('\n').Select(line => line.Split('=', 2))
                .Where(pair => pair.Length == 2 && pair[0].Trim().Equals("LyricPath", StringComparison.OrdinalIgnoreCase))
                .Select(pair => pair[1].Trim().Trim('"')).Where(Path.IsPathFullyQualified).ToArray();
            return found.Length > 0 ? found : fallbackDirectories;
        }
        catch (Exception e) when (Unreadable(e))
        {
            return fallbackDirectories;
        }
    }

    private IEnumerable<FileInfo> Files()
    {
        foreach (var directory in directories.Value)
        {
            FileInfo[] files;
            try { files = new DirectoryInfo(directory).GetFiles("*.krc"); }
            catch (Exception e) when (Unreadable(e)) { continue; }
            foreach (var file in files)
                if (file.Length is > 0 and <= MaxBytes && (file.Attributes & FileAttributes.ReparsePoint) == 0)
                    yield return file;
        }
    }

    public DateTime? LatestModificationUtc => Files().Max(file => (DateTime?)file.LastWriteTimeUtc);

    public LyricsCandidate? Find(Track track, CancellationToken ct = default)
    {
        if (track.Platform != "kugou" || LyricsSelection.IsExplicitInstrumental(track.Title, track.Album)) return null;
        if (track.Artist.Contains('、'))
            track = track with { Artist = track.Artist.Replace('、', ',') };

        var expected = TrackMatcher.NormalizedTitleFormatting(track.Title);
        foreach (var file in Files().OrderByDescending(f => f.LastWriteTimeUtc))
        {
            ct.ThrowIfCancellationRequested();
            var name = Path.GetFileNameWithoutExtension(file.Name);
            var suffix = Suffix.Match(name);
            var id = suffix.Success ? suffix.Groups["hash"].Value : null;
            if (suffix.Success) name = name[..suffix.Index];

            var split = name.IndexOf(" - ", StringComparison.Ordinal);
            if (split <= 0) continue;
            var artist = name[..split].Trim().Replace('、', ',');
            var title = name[(split + 3)..].Trim();
            if (title.Length == 0 || TrackMatcher.NormalizedTitleFormatting(title) != expected ||
                !TrackMatcher.ArtistsMatchWithCollabFallback(track.Artist, artist)) continue;
            try
            {
                using var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                if (stream.Length is <= 0 or > MaxBytes) continue;
                var bytes = new byte[stream.Length];
                stream.ReadExactly(bytes);
                var text = KugouSource.DecodeKrcBytes(bytes);
                var doc = LyricParser.ParseRich(text, true);
                if (doc.Lines.Count == 0 || doc.HasTimingAnomaly) continue;
                var total = Regex.Match(text, @"(?m)^\[total:(\d+)\]");
                var duration = total.Success ? long.Parse(total.Groups[1].Value,
                    System.Globalization.CultureInfo.InvariantCulture) / 1000d : doc.Lines[^1].End ?? 0;
                if (duration <= 0 || (track.Duration > 0 && Math.Abs(track.Duration - duration) > 5) ||
                    TrackMatcher.IdentityRejection(track, title, artist, null, duration) != null) continue;
                var candidate = new LyricsCandidate("Kugou", "kugou", id, title, artist, null, duration, doc,
                    TrackMatcher.Score(track, title, artist, duration), LiveIdentityVerified: true,
                    Evidence: LyricsEvidence.TimedLyrics);
                if (LyricsSelection.Rejection(candidate, track) == null) return candidate;
            }
            catch (Exception e) when (Unreadable(e)) { }
        }
        return null;
    }
}
