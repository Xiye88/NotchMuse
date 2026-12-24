using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed class NetEaseLocalQueueIndex(string queuePath, string historyPath, string? cacheDirectory = null)
{
    private const int MaximumBytes = 32 * 1024 * 1024;
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Netease", "CloudMusic");
    private static readonly Regex CacheFileName = new(@"^([1-9][0-9]{4,14})-[^\\/.]+\.(?:idx|uc|uc!|info)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public NetEaseLocalQueueIndex() : this(Path.Combine(DataDirectory, "webdata", "file", "queue"),
        Path.Combine(DataDirectory, "webdata", "file", "history"), Path.Combine(DataDirectory, "Cache", "Cache")) { }

    public NetEaseLocalQueueIndex(string queuePath, string historyPath) : this(queuePath, historyPath, null) { }

    private sealed record Recording(string Id, string Title, string TitleKey, string Artist, string Album, double Duration);
    private sealed record Cache(DateTime? Stamp, Recording[] Recordings);
    private readonly object gate = new();
    private Cache queue = new(null, []), history = new(null, []);

    public (DateTime? Queue, DateTime? History) ModificationTimes => (Stamp(queuePath), Stamp(historyPath));
    public DateTime? CacheModificationTime => LatestCacheWriteUtc();

    public IReadOnlyList<string> RecentCacheSongIds(int maxCount = 15) => maxCount <= 0 ? [] : ReadCacheFiles()
        .OrderByDescending(file => file.WriteTimeUtc)
        .Select(file => file.Id)
        .Distinct(StringComparer.Ordinal)
        .Take(maxCount)
        .ToArray();

    private DateTime? LatestCacheWriteUtc() => ReadCacheFiles().Max(file => (DateTime?)file.WriteTimeUtc);

    private List<(string Id, DateTime WriteTimeUtc)> ReadCacheFiles()
    {
        if (cacheDirectory is null) return [];
        try
        {
            var files = new List<(string, DateTime)>();
            foreach (var file in new DirectoryInfo(cacheDirectory).EnumerateFiles())
            {
                var match = CacheFileName.Match(file.Name);
                if (match.Success && IsSongId(match.Groups[1].Value))
                    files.Add((match.Groups[1].Value, file.LastWriteTimeUtc));
            }
            return files;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return [];
        }
    }

    public Track Enrich(Track track) => track.Platform == "netease" ? Enrich(track, ModificationTimes) : track;

    internal static bool IsSongId(string? id) =>
        id is { Length: >= 1 and <= 19 } && id[0] is >= '1' and <= '9' && id.All(char.IsAsciiDigit);

    public Track Enrich(Track track, (DateTime? Queue, DateTime? History) timestamps)
    {
        if (track.Platform != "netease" || string.IsNullOrWhiteSpace(track.Title) ||
            string.IsNullOrWhiteSpace(track.Artist)) return track;

        var title = TrackMatcher.NormalizedTitleFormatting(FoldWidth(track.Title));
        var normalizedTrack = track with { Title = FoldWidth(track.Title), Artist = FoldWidth(track.Artist),
            Album = FoldWidth(track.Album) };
        if (TrackMatcher.ArtistGroup(normalizedTrack.Artist).Count == 0) return track;
        var instrumental = LyricsSelection.IsExplicitInstrumental(normalizedTrack.Title, normalizedTrack.Album);
        Recording[] Matches(Recording[] rows) => rows.Where(row =>
            row.TitleKey == title &&
            TrackMatcher.ArtistsMatchWithCollabFallback(normalizedTrack.Artist, row.Artist) &&
            (!IsSongId(track.NativeId) || row.Id == track.NativeId) &&
            (track.Duration <= 0 || Math.Abs(row.Duration - track.Duration) <= 5) &&
            (instrumental || !LyricsSelection.IsExplicitInstrumental(row.Title, row.Album)) &&
            TrackMatcher.IdentityRejection(normalizedTrack, row.Title, row.Artist,
                row.Album.Length == 0 ? null : FoldWidth(row.Album), row.Duration) is null)
            .ToArray();

        Recording[] CollapseDuplicates(IEnumerable<Recording> rows)
        {
            var unique = new List<Recording>();
            foreach (var row in rows)
            {
                if (unique.Any(existing => existing.Id == row.Id ||
                    Math.Abs(existing.Duration - row.Duration) <= 1 &&
                    existing.TitleKey == row.TitleKey &&
                    TrackMatcher.ArtistsMatchWithCollabFallback(existing.Artist, row.Artist))) continue;
                unique.Add(row);
            }
            return unique.ToArray();
        }

        lock (gate)
        {
            var matches = CollapseDuplicates(Matches(ReadIfChanged(queuePath, "queue", timestamps.Queue, ref queue)));
            if (matches.Length == 0)
                matches = CollapseDuplicates(Matches(ReadIfChanged(historyPath, "history", timestamps.History, ref history)));
            // With conflicting local recordings, leave identification to the normal provider flow.
            if (matches.Length != 1) return track;
            var match = matches[0];
            return track with
            {
                Duration = track.Duration > 0 ? track.Duration : match.Duration,
                Album = string.IsNullOrWhiteSpace(track.Album) ? match.Album : track.Album,
                NativeId = string.IsNullOrWhiteSpace(track.NativeId) ? match.Id : track.NativeId
            };
        }
    }

    private static string FoldWidth(string value) => value.Normalize(NormalizationForm.FormKC);

    private static DateTime? Stamp(string path)
    {
        try
        {
            var file = new FileInfo(path);
            return file.Exists ? file.LastWriteTimeUtc : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static Recording[] ReadIfChanged(string path, string arrayName, DateTime? stamp, ref Cache cache)
    {
        if (stamp == cache.Stamp) return cache.Recordings;
        try
        {
            Recording[] parsed = stamp is null ? [] : Read(path, arrayName);
            if (Stamp(path) != stamp) return [];
            cache = new(stamp, parsed);
            return parsed;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or ArgumentException)
        {
            cache = new(stamp, []);
            return [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return [];
        }
    }

    private static Recording[] Read(string path, string arrayName)
    {
        using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var length = input.Length;
        if (length is <= 0 or > MaximumBytes) return [];
        var bytes = new byte[(int)length];
        input.ReadExactly(bytes);
        if (input.ReadByte() != -1) return [];
        var offset = bytes.AsSpan().StartsWith("\uFEFF"u8) ? 3 : 0;
        using var json = JsonDocument.Parse(bytes.AsMemory(offset));
        var entries = json.RootElement.ValueKind == JsonValueKind.Array ? json.RootElement : Field(json.RootElement, arrayName);
        if (entries.ValueKind != JsonValueKind.Array) return [];

        var records = new List<Recording>();
        foreach (var item in entries.EnumerateArray())
        {
            var wrapped = Field(item, "track");
            var row = wrapped.ValueKind == JsonValueKind.Object ? wrapped : item;
            var id = Field(row, "id");
            var songId = id.ValueKind == JsonValueKind.Number ? id.GetRawText() : Text(id);
            var title = Text(Field(row, "name"));
            var artist = Artists(Field(row, "artists"));
            if (artist.Length == 0) artist = Artists(Field(row, "ar"));
            var album = Text(Field(Field(row, "album"), "name"));
            if (album.Length == 0) album = Text(Field(Field(row, "al"), "name"));
            var duration = Seconds(Field(row, "duration"));
            if (duration <= 0) duration = Seconds(Field(row, "dt"));
            if (IsSongId(songId) && title.Length > 0 && artist.Length > 0 && duration > 0)
            {
                var foldedTitle = FoldWidth(title);
                records.Add(new(songId, foldedTitle, TrackMatcher.NormalizedTitleFormatting(foldedTitle),
                    FoldWidth(artist), album, duration));
            }
        }
        return records.ToArray();
    }

    private static JsonElement Field(JsonElement item, string name) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var field) ? field : default;

    private static string Text(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString()!.Trim() : "";

    private static string Artists(JsonElement value) => value.ValueKind == JsonValueKind.Array
        ? string.Join(", ", value.EnumerateArray().Select(item => Text(Field(item, "name"))).Where(name => name.Length > 0))
        : "";

    private static double Seconds(JsonElement value)
    {
        var text = value.ValueKind == JsonValueKind.Number ? value.GetRawText() : Text(value);
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var ms) &&
            double.IsFinite(ms) && ms > 0 ? ms / 1000 : 0;
    }
}
