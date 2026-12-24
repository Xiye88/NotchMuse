using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed class NetEaseLocalQueueIndex(string queuePath, string historyPath, string? cacheDirectory = null,
    string? webDbPath = null)
{
    private const int MaximumBytes = 32 * 1024 * 1024;
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Netease", "CloudMusic");
    private static readonly Regex CacheFileName = new(@"^([1-9][0-9]{4,14})-[^\\/.]+\.(?:idx|uc|uc!|info)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex SqlIdentifier = new(@"\A[A-Za-z0-9_]+\z", RegexOptions.CultureInvariant);
    private static readonly string[] WebDbTables =
        ["web_track", "web_history", "web_queue", "web_cloud_track", "web_offline_track"];
    private static readonly string[] WebDbJsonColumns = ["track", "detail", "json", "data", "content", "info"];

    public NetEaseLocalQueueIndex() : this(Path.Combine(DataDirectory, "webdata", "file", "queue"),
        Path.Combine(DataDirectory, "webdata", "file", "history"), Path.Combine(DataDirectory, "Cache", "Cache"),
        Path.Combine(DataDirectory, "Library", "webdb.dat")) { }

    public NetEaseLocalQueueIndex(string queuePath, string historyPath) : this(queuePath, historyPath, null, null) { }

    public NetEaseLocalQueueIndex(string queuePath, string historyPath, string? cacheDirectory) :
        this(queuePath, historyPath, cacheDirectory, null) { }

    private sealed record Recording(string Id, string Title, string TitleKey, string Artist, string Album, double Duration);
    private sealed record Cache(DateTime? Stamp, Recording[] Recordings);
    private readonly object gate = new();
    private Cache queue = new(null, []), history = new(null, []);

    public (DateTime? Queue, DateTime? History) ModificationTimes => (Stamp(queuePath), Stamp(historyPath));
    public DateTime? CacheModificationTime
    {
        get
        {
            var cacheStamp = LatestCacheWriteUtc();
            var webDbStamp = webDbPath is null ? null : Stamp(webDbPath);
            return cacheStamp is null || webDbStamp > cacheStamp ? webDbStamp : cacheStamp;
        }
    }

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

        var normalizedTrack = NormalizeTrack(track);
        if (TrackMatcher.ArtistGroup(normalizedTrack.Artist).Count == 0) return track;
        lock (gate)
        {
            var matches = CollapseDuplicates(Matches(normalizedTrack,
                ReadIfChanged(queuePath, "queue", timestamps.Queue, ref queue)));
            if (matches.Length == 0)
                matches = CollapseDuplicates(Matches(normalizedTrack,
                    ReadIfChanged(historyPath, "history", timestamps.History, ref history)));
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

    public Track EnrichFromWebDb(Track track)
    {
        if (track.Platform != "netease" || IsSongId(track.NativeId) ||
            string.IsNullOrWhiteSpace(track.Title) || string.IsNullOrWhiteSpace(track.Artist) ||
            webDbPath is null || !File.Exists(webDbPath)) return track;

        try
        {
            var normalizedTrack = NormalizeTrack(track);
            if (TrackMatcher.ArtistGroup(normalizedTrack.Artist).Count == 0) return track;
            var title = normalizedTrack.Title.Trim();
            var bracket = title.IndexOf('(');
            var keyword = bracket >= 0 ? title[..bracket].TrimEnd() : title;
            if (keyword.Length < 2) keyword = title;
            var pattern = "%" + keyword.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = webDbPath,
                Mode = SqliteOpenMode.ReadOnly,
                Cache = SqliteCacheMode.Default,
                // Release the player's file after each lookup and bound managed retries for busy reads.
                Pooling = false,
                DefaultTimeout = 1
            }.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA query_only = ON; PRAGMA busy_timeout = 150;";
            command.ExecuteNonQuery();

            var matches = CollapseDuplicates(Matches(normalizedTrack, ReadWebDbRecordings(connection, pattern)));
            if (matches.Length != 1) return track;
            var match = matches[0];
            return track with
            {
                Duration = track.Duration > 0 ? track.Duration : match.Duration,
                Album = string.IsNullOrWhiteSpace(track.Album) ? match.Album : track.Album,
                NativeId = match.Id
            };
        }
        catch (Exception)
        {
            // The live database is optional. Locked, replaced, or unreadable data leaves the track unchanged.
            return track;
        }
    }

    private static IEnumerable<Recording> ReadWebDbRecordings(SqliteConnection connection, string pattern)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table'";
        var tables = new List<string>();
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                var name = reader.GetString(0);
                if (SqlIdentifier.IsMatch(name) && (WebDbTables.Contains(name, StringComparer.OrdinalIgnoreCase) ||
                    name.Contains("track", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("history", StringComparison.OrdinalIgnoreCase)))
                    tables.Add(name);
            }
        }

        foreach (var table in tables.OrderBy(name => NamePriority(name, WebDbTables)))
        {
            command.CommandText = $"PRAGMA table_info(\"{table}\")";
            var columns = new List<string>();
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    var name = reader.GetString(1);
                    var type = reader.GetString(2).ToUpperInvariant();
                    if (SqlIdentifier.IsMatch(name) && (type.Length == 0 || type == "JSON" ||
                        type.Contains("TEXT") || type.Contains("CHAR") || type.Contains("CLOB")))
                        columns.Add(name);
                }
            }

            foreach (var column in columns.OrderBy(name => NamePriority(name, WebDbJsonColumns)))
            {
                command.CommandText = $"""
                    SELECT "{column}" FROM "{table}" WHERE "{column}" LIKE @pattern ESCAPE '\' LIMIT 50
                    """;
                command.Parameters.AddWithValue("@pattern", pattern);
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (reader.IsDBNull(0)) continue;
                        var json = reader.GetString(0).TrimStart();
                        if (!json.StartsWith('{')) continue;
                        Recording? recording;
                        try
                        {
                            using var document = JsonDocument.Parse(json);
                            recording = ReadRecording(document.RootElement);
                        }
                        catch (JsonException) { continue; }
                        if (recording is not null) yield return recording;
                    }
                }
                command.Parameters.Clear();
            }
        }
    }

    private static int NamePriority(string name, string[] preferred)
    {
        var index = Array.FindIndex(preferred, value => value.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index < 0 ? preferred.Length : index;
    }

    private static Track NormalizeTrack(Track track) => track with
    {
        Title = FoldWidth(track.Title), Artist = FoldWidth(track.Artist), Album = FoldWidth(track.Album)
    };

    private static IEnumerable<Recording> Matches(Track normalizedTrack, IEnumerable<Recording> rows)
    {
        var title = TrackMatcher.NormalizedTitleFormatting(normalizedTrack.Title);
        var instrumental = LyricsSelection.IsExplicitInstrumental(normalizedTrack.Title, normalizedTrack.Album);
        return rows.Where(row =>
            row.TitleKey == title &&
            TrackMatcher.ArtistsMatchWithCollabFallback(normalizedTrack.Artist, row.Artist) &&
            (!IsSongId(normalizedTrack.NativeId) || row.Id == normalizedTrack.NativeId) &&
            (normalizedTrack.Duration <= 0 || Math.Abs(row.Duration - normalizedTrack.Duration) <= 5) &&
            (instrumental || !LyricsSelection.IsExplicitInstrumental(row.Title, row.Album)) &&
            TrackMatcher.IdentityRejection(normalizedTrack, row.Title, row.Artist,
                row.Album.Length == 0 ? null : FoldWidth(row.Album), row.Duration) is null);
    }

    private static Recording[] CollapseDuplicates(IEnumerable<Recording> rows)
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
            if (ReadRecording(item) is { } recording) records.Add(recording);
        return records.ToArray();
    }

    private static Recording? ReadRecording(JsonElement item)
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
        if (!IsSongId(songId) || title.Length == 0 || artist.Length == 0 || duration <= 0) return null;

        var foldedTitle = FoldWidth(title);
        return new(songId, foldedTitle, TrackMatcher.NormalizedTitleFormatting(foldedTitle), FoldWidth(artist), album, duration);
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
