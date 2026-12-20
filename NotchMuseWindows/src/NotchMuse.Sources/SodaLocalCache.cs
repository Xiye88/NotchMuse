using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed class SodaLocalQueueIndex(string queuePath, string? entriesPath = null)
{
    private const int MiB = 1024 * 1024;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly string SodaDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SodaMusic");

    public SodaLocalQueueIndex() : this(Path.Combine(SodaDirectory, "LunaStorage", "QueueCache"),
        Path.Combine(SodaDirectory, "LunaCacheV2", "entries.db")) { }

    public sealed record Recording(string Id, string Title, string Artist, double Duration, string? Album,
        bool RequiresArtistConfirmation = false);

    private sealed record Entry(string Id, string ArtistWindow, bool HasArtistCredit);
    private readonly object gate = new();
    private DateTime? queueDate, entriesDate;
    private Recording[] queue = [];
    private Dictionary<string, List<Entry>> entries = new(StringComparer.Ordinal);

    public (DateTime? Queue, DateTime? Entries) ModificationTimes => (Stamp(queuePath), Stamp(entriesPath));

    private static DateTime? Stamp(string? path)
    {
        if (path is null) return null;
        var info = new FileInfo(path);
        return info.Exists ? info.LastWriteTimeUtc : null;
    }

    public IReadOnlyList<Recording> QueueTracks()
    {
        lock (gate)
        {
            var stamp = Stamp(queuePath);
            if (stamp == queueDate) return queue;
            try
            {
                Recording[] parsed = stamp is null ? [] : ReadQueue(queuePath);
                if (Stamp(queuePath) != stamp) return [];
                queueDate = stamp;
                return queue = parsed;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            {
                return [];
            }
        }
    }

    public Recording? MatchEntry(Track track)
    {
        lock (gate)
        {
            var stamp = Stamp(entriesPath);
            if (stamp != entriesDate)
            {
                try
                {
                    var parsed = stamp is null || entriesPath is null
                        ? new Dictionary<string, List<Entry>>(StringComparer.Ordinal) : ReadEntries(entriesPath);
                    if (Stamp(entriesPath) != stamp) return null;
                    entriesDate = stamp;
                    entries = parsed;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
            }

            if (!entries.TryGetValue(TrackMatcher.NormalizedTitleFormatting(track.Title), out var matches)) return null;
            var credits = Regex.Split(track.Artist, @"(?i)\s+(?:feat\.?|ft\.?|featuring|x)\s+|[,，;/×、&＆]")
                .Prepend(track.Artist).Select(CompactArtist).Where(artist => artist.Length > 0).ToArray();
            var verified = matches.FirstOrDefault(entry =>
                credits.Any(artist => entry.ArtistWindow.Contains(artist, StringComparison.Ordinal)));
            if (verified is null && (matches.Count != 1 || matches[0].HasArtistCredit)) return null;
            return new((verified ?? matches[0]).Id, track.Title, track.Artist, track.Duration, track.Album, verified is null);
        }
    }

    private static string CompactArtist(string value) =>
        string.Concat(TrackMatcher.Simplified(value).ToLowerInvariant().Where(c => !char.IsWhiteSpace(c)));

    private static FileStream OpenRead(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    private static Recording[] ReadQueue(string path)
    {
        using var file = OpenRead(path);
        if (file.Length is < 6 or > 32 * MiB) return [];
        Span<byte> header = stackalloc byte[6];
        file.ReadExactly(header);
        if (!header[..4].SequenceEqual("LUNA"u8) || header[4] != 0x1f || header[5] != 0x8b) return [];
        file.Position = 4;
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var json = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int count;
        while ((count = gzip.Read(buffer)) > 0)
        {
            if (json.Length + count > 16 * MiB) return [];
            json.Write(buffer, 0, count);
        }
        json.Position = 0;
        return Objects(JsonNode.Parse(json)).Select(row => Metadata(row))
            .Where(row => IsTrackId(row.Id) && row.Title.Length > 0 && row.Artist.Length > 0 && row.Duration > 0)
            .Distinct().ToArray();
    }

    private static Dictionary<string, List<Entry>> ReadEntries(string path)
    {
        using var file = OpenRead(path);
        var index = new Dictionary<string, List<Entry>>(StringComparer.Ordinal);
        var length = file.Length;
        if (length > 64 * MiB) return index;
        var bytes = new byte[(int)length];
        file.ReadExactly(bytes);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var nextRecord = bytes.Length;
        var searchEnd = bytes.Length;
        while (bytes.AsSpan(0, searchEnd).LastIndexOf("track"u8) is var marker && marker >= 0)
        {
            searchEnd = marker;
            var markerEnd = marker + 5;
            if (markerEnd > nextRecord || Header(bytes, marker) is not { } header) continue;
            var window = Encoding.UTF8.GetString(bytes, markerEnd, Math.Min(markerEnd + 600, nextRecord) - markerEnd);
            nextRecord = header.Start;
            if (!seen.Add(header.Id)) continue;
            var title = TrackMatcher.NormalizedTitleFormatting(header.Title);
            if (title.Length == 0) continue;
            var hasCredit = Regex.IsMatch(window, @"(?:\A[\s\p{Cc}\uFFFD]*|\uFFFD)[0-9]{15,20}[\s\p{Cc}\uFFFD]{0,2}\p{L}");
            if (!index.TryGetValue(title, out var matches)) index[title] = matches = [];
            matches.Add(new(header.Id, CompactArtist(window), hasCredit));
        }
        return index;
    }

    private static (int Start, string Id, string Title)? Header(byte[] bytes, int marker)
    {
        var limit = Math.Max(0, marker - 160);
        var titleEnd = marker > 0 && bytes[marker - 1] == 0xa5 ? marker - 1 : marker;
        for (var start = titleEnd - 1; start >= limit; start--)
        {
            if (!IsDigit(bytes[start])) continue;
            var end = start + 1;
            while (start > limit && IsDigit(bytes[start - 1])) start--;
            if (end - start is < 15 or > 20 || start > 0 && IsDigit(bytes[start - 1])) continue;
            if (ReadTitle(bytes.AsSpan(end, titleEnd - end)) is { } title)
                return (start, Encoding.ASCII.GetString(bytes, start, end - start), title);
        }
        return null;
    }

    private static string? ReadTitle(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length == 0) return null;
        if (bytes.Length > 2 && bytes[0] is (0xd9 or 0) && bytes[1] == bytes.Length - 2)
            bytes = bytes[2..];
        else if (bytes[0] == bytes.Length - 1 || bytes[0] is >= 0xa0 and <= 0xbf && bytes[0] - 0xa0 == bytes.Length - 1)
            bytes = bytes[1..];
        try
        {
            var title = StrictUtf8.GetString(bytes).Trim();
            return title.Length is > 0 and <= 140 && !title.Any(char.IsControl) ? title : null;
        }
        catch (DecoderFallbackException) { return null; }
    }

    private static bool IsDigit(byte value) => value is >= (byte)'0' and <= (byte)'9';
    internal static bool IsTrackId(string id) => id.Length is >= 15 and <= 20 && id.All(char.IsAsciiDigit);

    internal static IEnumerable<JsonObject> Objects(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            yield return obj;
            foreach (var child in obj.SelectMany(pair => Objects(pair.Value))) yield return child;
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array.SelectMany(Objects)) yield return child;
        }
    }

    internal static Recording Metadata(JsonObject row)
    {
        static string Text(JsonNode? value) => value is JsonValue ? value.ToString() : "";
        static string Name(JsonNode? value) => value is JsonObject obj ? Text(obj["name"]) : Text(value);
        var artist = row["artists"] switch
        {
            JsonObject obj when obj["name"] is JsonArray names => string.Join(", ", names.Select(Text).Where(n => n.Length > 0)),
            JsonArray array => string.Join(", ", array.Select(Name).Where(n => n.Length > 0)),
            var value => Name(value)
        };
        var duration = double.TryParse(Text(row["duration"] ?? row["duration_ms"] ?? row["durationMs"]),
            NumberStyles.Float, CultureInfo.InvariantCulture, out var ms) && double.IsFinite(ms) && ms > 0 ? ms / 1000 : 0;
        var album = Name(row["album"] ?? row["album_name"] ?? row["albumName"]);
        return new(Text(row["id"] ?? row["track_id"]), Text(row["name"]), artist, duration,
            album.Length > 0 ? album : null);
    }
}
