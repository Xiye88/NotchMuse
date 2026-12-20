using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NotchMuse.Core;

namespace NotchMuse.Sources;

public sealed class AmllLyricsSource(HttpClient client, string? cachePath = null) : ILyricsSource
{
    private const string IndexPath = "metadata/raw-lyrics-index.jsonl";
    private const int IndexLimit = 8 * 1024 * 1024;
    private const int LyricLimit = 2 * 1024 * 1024;
    private static readonly TimeSpan IndexTtl = TimeSpan.FromHours(24);
    private readonly string indexFile = cachePath ?? GetCachePath();
    private readonly object indexLock = new();
    private IndexRow[] index = [];
    private DateTimeOffset freshUntil, nextAttempt;
    private Task? indexLoad;

    public string Name => "AMLL";

    public static string GetCachePath(bool preview = false) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        preview ? "NotchMuse Preview" : "NotchMuse", "Cache", "amll-index.jsonl");

    private sealed record NativeId(string Platform, string Key, string Id, string Path);
    private sealed record IndexRow(string Filename, Dictionary<string, string[]> Fields, HashSet<string> Titles);
    private sealed record Recording(string Title, string Artist, string? Album, int Score);

    private static NativeId? Native(Track track)
    {
        if (track.NativeId is not { } raw) return null;
        var (folder, key, pattern) = track.Platform switch
        {
            "spotify" => ("spotify-lyrics", "spotifyId", @"\A[A-Za-z0-9]{22}\z"),
            "apple" => ("am-lyrics", "appleMusicId", @"\A[0-9]{1,15}\z"),
            "netease" => ("ncm-lyrics", "ncmMusicId", @"\A[0-9]{1,12}\z"),
            "qq" => ("qq-lyrics", "qqMusicId", @"\A[A-Za-z0-9]{1,32}\z"),
            _ => ("", "", "")
        };
        var id = track.Platform == "spotify" && raw.StartsWith("spotify:track:", StringComparison.Ordinal) ? raw[14..] : raw;
        return folder.Length > 0 && Regex.IsMatch(id, pattern)
            ? new(track.Platform, key, id, folder + "/" + id + ".ttml") : null;
    }

    public static string? DirectPath(Track track) => Native(track)?.Path;

    public async Task<LyricsCandidate?> FetchAsync(Track track, CancellationToken cancellationToken)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(TimeSpan.FromSeconds(1.5));
        var ct = budget.Token;
        try
        {
            var native = Native(track);
            if (native is not null && await DownloadAsync(native.Path, ct).ConfigureAwait(false) is { } direct &&
                Candidate(direct, track, native, direct: true) is { } online &&
                LyricsSelection.Rejection(online, track) is null)
                return online;

            ct.ThrowIfCancellationRequested();
            var hits = Matches(track, native);
            if (hits.Length == 0 || hits.Length > 1 && hits[0].Rank == hits[1].Rank) return null;
            var row = hits[0].Row;
            if (await DownloadAsync("raw-lyrics/" + row.Filename, ct).ConfigureAwait(false) is not { } raw ||
                Candidate(raw, track, native, row) is not { } candidate ||
                LyricsSelection.Rejection(candidate, track) is not null)
                return null;
            return candidate;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return null; }
    }

    internal async Task<IReadOnlyList<LyricsCandidate>> SearchManualAsync(Track track, CancellationToken ct)
    {
        Snapshot();
        Task? loading;
        lock (indexLock) loading = indexLoad;
        if (loading is not null) await loading.WaitAsync(ct).ConfigureAwait(false);

        var key = TrackMatcher.ParseTitle(track.Title).Name;
        var rows = Snapshot().Where(row => row.Titles.Contains(key))
            .Select(row =>
            {
                var title = Values(row.Fields, "musicName").FirstOrDefault(name => TrackMatcher.ParseTitle(name).Name == key) ?? track.Title;
                var artist = string.Join(", ", Values(row.Fields, "artists"));
                var duration = Duration(row.Fields) ?? 0;
                return new LyricsCandidate(Name, "amll", row.Filename, title, artist, Values(row.Fields, "album").FirstOrDefault(),
                    duration, new([]), TrackMatcher.Score(track, title, artist, duration));
            })
            .OrderByDescending(row => row.MatcherScore).Take(6).ToList();

        if (Native(track) is { } native && await DownloadAsync(native.Path, ct).ConfigureAwait(false) is { } direct &&
            Candidate(direct, track, native, direct: true) is { } exact)
            rows.Insert(0, exact);
        return rows;
    }

    internal async Task<LyricsCandidate?> LoadManualAsync(LyricsCandidate candidate, CancellationToken ct)
    {
        if (candidate.Document.Lines.Count > 0) return candidate;
        if (candidate.Id is not { } filename || !Regex.IsMatch(filename, @"\A[A-Za-z0-9_-]+\.ttml\z"))
            return null;
        var raw = await DownloadAsync("raw-lyrics/" + filename, ct).ConfigureAwait(false);
        if (raw is null) return null;
        var document = LyricParser.ParseTtml(raw);
        return document.Lines.Count > 0 ? candidate with { Document = document } : null;
    }

    private (IndexRow Row, int Rank)[] Matches(Track track, NativeId? native)
    {
        var title = TrackMatcher.ParseTitle(track.Title).Name;
        var isrc = NormalizeIsrc(track.Isrc);
        var matches = new List<(IndexRow Row, int Rank)>();
        foreach (var row in Snapshot())
        {
            var exact = native is not null && Values(row.Fields, native.Key).Contains(native.Id);
            var sameIsrc = isrc is not null && Values(row.Fields, "isrc").Select(NormalizeIsrc).Contains(isrc);
            if (!exact && !sameIsrc && !row.Titles.Contains(title)) continue;
            if (Identity(row.Fields, track, Duration(row.Fields) ?? (track.HasKnownDuration ? track.Duration : 1)) is not { } identity)
                continue;
            var rank = exact ? 3 : sameIsrc ? 2 : TrackMatcher.AlbumMatches(identity.Album, track) ? 1 : 0;
            matches.Add((row, rank));
        }
        return matches.OrderByDescending(hit => hit.Rank).ThenBy(hit => hit.Row.Filename, StringComparer.Ordinal).ToArray();
    }

    private LyricsCandidate? Candidate(string text, Track track, NativeId? native, IndexRow? row = null, bool direct = false)
    {
        var document = LyricParser.ParseTtml(text);
        if (document.Lines.Count == 0 || document.Ttml is not { } ttml) return null;
        var fields = ttml.Fields;
        var indexed = row?.Fields ?? new Dictionary<string, string[]>();
        static Dictionary<string, string[]> Merge(IReadOnlyDictionary<string, string[]> first,
            IReadOnlyDictionary<string, string[]> second)
        {
            var result = new Dictionary<string, string[]>(first);
            foreach (var (key, values) in second) result.TryAdd(key, values);
            return result;
        }

        var exact = false;
        if (native is not null)
        {
            var lists = new[] { Values(fields, native.Key), Values(indexed, native.Key) }.Where(values => values.Length > 0).ToArray();
            if (lists.Any(values => !values.Contains(native.Id))) return null;
            exact = lists.Length > 0 || direct && native.Platform != "netease";
        }
        if (direct && !exact) return null;

        var isrcLists = new[] { fields, indexed }.Select(metadata =>
            Values(metadata, "isrc").Select(NormalizeIsrc).OfType<string>().ToHashSet()).Where(values => values.Count > 0).ToArray();
        var isrcs = isrcLists.FirstOrDefault() ?? [];
        foreach (var values in isrcLists.Skip(1)) isrcs.IntersectWith(values);
        if (isrcLists.Length > 0 && isrcs.Count == 0) return null;
        var expectedIsrc = NormalizeIsrc(track.Isrc);
        if (expectedIsrc is not null && isrcs.Count > 0 && !isrcs.Contains(expectedIsrc)) return null;
        var sameIsrc = expectedIsrc is not null && isrcs.Contains(expectedIsrc);
        var confirmed = exact || sameIsrc;
        var reportedDurations = new[] { Duration(fields), Duration(indexed) }.OfType<double>().ToArray();
        if (track.HasKnownDuration && reportedDurations.Any(value => Math.Abs(value - track.Duration) > (track.IsMusicVideo ? 22 : 5)))
            return null;
        var duration = reportedDurations.Length > 0 ? reportedDurations[0] : confirmed && track.HasKnownDuration ? track.Duration : ttml.Duration;
        if (duration is not > 0 || Identity(Merge(fields, indexed), track, duration.Value) is not { } identity ||
            Identity(Merge(indexed, fields), track, duration.Value) is null)
            return null;

        return new(Name, exact ? native!.Platform : "amll", exact ? native!.Id : row?.Filename,
            identity.Title, identity.Artist, identity.Album, duration.Value, document, identity.Score,
            sameIsrc ? expectedIsrc : isrcs.Count == 1 ? isrcs.First() : null,
            Evidence: confirmed ? LyricsEvidence.TimedLyrics : LyricsEvidence.UserContribution);
    }

    private static string[] Values(IReadOnlyDictionary<string, string[]> fields, string key) =>
        fields.TryGetValue(key, out var values) ? values : [];

    private static double? Duration(IReadOnlyDictionary<string, string[]> metadata)
    {
        foreach (var item in Values(metadata, "duration"))
            if (double.TryParse(item.TrimEnd('s'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
                double.IsFinite(value) && value > 0) return value;
        return null;
    }

    private static Recording? Identity(IReadOnlyDictionary<string, string[]> fields, Track track, double duration)
    {
        var artist = string.Join(", ", Values(fields, "artists"));
        if (string.IsNullOrWhiteSpace(artist) || !double.IsFinite(duration) || duration <= 0 || duration >= 24 * 3600) return null;
        var albums = Values(fields, "album").Where(album => !string.IsNullOrWhiteSpace(album)).ToArray();
        var albumOptions = albums.Length == 0 ? new string?[] { null } : albums;
        foreach (var title in Values(fields, "musicName"))
        {
            var score = TrackMatcher.Score(track, title, artist, duration);
            if (score < 82) continue;
            var compatible = albumOptions.Where(album => !LyricsSelection.IsExplicitInstrumental(title, album ?? "") &&
                TrackMatcher.IdentityRejection(track, title, artist, album, duration) is null).ToArray();
            if (compatible.Length > 0)
                return new(title, artist, compatible.FirstOrDefault(album => TrackMatcher.AlbumMatches(album, track)) ?? compatible[0], score);
        }
        return null;
    }

    private static string? NormalizeIsrc(string? raw)
    {
        var compact = raw?.Trim().ToUpperInvariant().Replace("-", "", StringComparison.Ordinal);
        return compact is not null && Regex.IsMatch(compact, @"\A[A-Z]{2}[A-Z0-9]{3}[0-9]{7}\z") ? compact : null;
    }

    private IndexRow[] Snapshot()
    {
        lock (indexLock)
        {
            var now = DateTimeOffset.UtcNow;
            if (freshUntil > now) return index;
            if (nextAttempt <= now)
            {
                nextAttempt = DateTimeOffset.MaxValue;
                indexLoad = Task.Run(LoadIndexAsync);
            }
            return [];
        }
    }

    private async Task LoadIndexAsync()
    {
        IndexRow[] rows = [];
        var expires = DateTimeOffset.UtcNow.Add(IndexTtl);
        try
        {
            var info = new FileInfo(indexFile);
            if (info.Exists && info.Length <= IndexLimit && info.LastWriteTimeUtc.Add(IndexTtl) > DateTime.UtcNow)
            {
                rows = Decode(await File.ReadAllTextAsync(indexFile).ConfigureAwait(false));
                if (rows.Length > 0)
                {
                    FinishIndex(rows, info.LastWriteTimeUtc.Add(IndexTtl));
                    return;
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }

        try
        {
            // A parent request can end before the first download completes.
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            if (await DownloadAsync(IndexPath, timeout.Token).ConfigureAwait(false) is { } text)
            {
                rows = Decode(text);
                if (rows.Length > 0) await SaveIndexAsync(text).ConfigureAwait(false);
            }
            expires = DateTimeOffset.UtcNow.Add(IndexTtl);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or OperationCanceledException) { }
        finally
        {
            FinishIndex(rows, expires);
        }
    }

    private void FinishIndex(IndexRow[] rows, DateTimeOffset expires)
    {
        lock (indexLock)
        {
            index = rows;
            freshUntil = rows.Length > 0 ? expires : DateTimeOffset.MinValue;
            nextAttempt = rows.Length > 0 ? expires : DateTimeOffset.UtcNow.AddMinutes(1);
        }
    }

    private async Task SaveIndexAsync(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(indexFile)!);
        var temp = indexFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temp, text).ConfigureAwait(false);
            File.Move(temp, indexFile, overwrite: true);
        }
        finally { File.Delete(temp); }
    }

    private static IndexRow[] Decode(string text)
    {
        var rows = new Dictionary<string, IndexRow>(StringComparer.Ordinal);
        using var lines = new StringReader(text);
        while (lines.ReadLine() is { } line)
        {
            try
            {
                using var json = JsonDocument.Parse(line);
                var entry = json.RootElement;
                if (entry.GetProperty("rawLyricFile").GetString() is not { } filename ||
                    !Regex.IsMatch(filename, @"\A[A-Za-z0-9_-]{1,128}\.ttml\z")) continue;
                var fields = new Dictionary<string, string[]>(StringComparer.Ordinal);
                foreach (var pair in entry.GetProperty("metadata").EnumerateArray())
                {
                    if (pair.GetArrayLength() != 2 || pair[0].GetString() is not { } key) continue;
                    var values = pair[1].EnumerateArray().Select(value => value.GetString()).OfType<string>();
                    fields[key] = [.. Values(fields, key), .. values];
                }
                rows.TryAdd(filename, new(filename, fields, Values(fields, "musicName")
                    .Select(title => TrackMatcher.ParseTitle(title).Name).ToHashSet()));
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException) { }
        }
        return rows.Values.ToArray();
    }

    private async Task<string?> DownloadAsync(string path, CancellationToken ct)
    {
        var limit = path == IndexPath ? IndexLimit : LyricLimit;
        foreach (var mirror in new[] { "https://cdn.jsdelivr.net/gh/amll-dev/amll-ttml-db@main/",
            "https://raw.githubusercontent.com/amll-dev/amll-ttml-db/main/" })
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var response = await client.GetAsync(mirror + path, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > limit) continue;
                await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                using var output = new MemoryStream();
                var buffer = new byte[8192];
                int count;
                while ((count = await stream.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0 && output.Length + count <= limit)
                    output.Write(buffer, 0, count);
                if (count == 0) return new UTF8Encoding(false, true).GetString(output.ToArray());
            }
            catch (Exception error) when (error is HttpRequestException or IOException or DecoderFallbackException) { }
        }
        return null;
    }
}
