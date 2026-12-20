using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NotchMuse.Core;

public sealed record ManualLyricOverride(LyricsCandidate? Candidate, double OffsetSeconds);

public sealed class ManualLyricsStore
{
    private readonly object gate = new();
    private readonly string file;
    private Dictionary<string, ManualLyricOverride> records = new(StringComparer.Ordinal);
    private readonly bool unreadable;

    public ManualLyricsStore(string? directory = null, bool isTestBuild = false)
    {
        file = Path.Combine(directory ?? DefaultDirectory,
            isTestBuild ? "manual_lyrics_overrides_test.json" : "manual_lyrics_overrides.json");
        try
        {
            records = JsonSerializer.Deserialize<Dictionary<string, ManualLyricOverride>>(File.ReadAllBytes(file)) ?? records;
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            unreadable = true;
        }
    }

    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NotchMuse");

    public ManualLyricOverride? Get(string key)
    {
        lock (gate) return records.GetValueOrDefault(key);
    }

    public bool TrySave(string targetKey, string? currentKey, ManualLyricOverride? value)
    {
        if (targetKey != currentKey) return false;
        if (value is not null && !double.IsFinite(value.OffsetSeconds)) throw new ArgumentOutOfRangeException(nameof(value));
        lock (gate)
        {
            if (unreadable) throw new InvalidDataException("Cannot read the existing lyrics overrides.");
            var next = new Dictionary<string, ManualLyricOverride>(records, StringComparer.Ordinal);
            if (value is null) next.Remove(targetKey);
            else next[targetKey] = value with { OffsetSeconds = Math.Clamp(value.OffsetSeconds, -10, 10) };
            WriteAtomically(file, JsonSerializer.SerializeToUtf8Bytes(next));
            records = next;
            return true;
        }
    }

    public static double PlaybackPosition(double position, double globalOffset, double trackOffset) =>
        position + globalOffset + trackOffset;

    public static string RecordingKey(Track track)
    {
        static string Normalize(string text) => string.Join(' ', text.Normalize(NormalizationForm.FormC)
            .ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Replace("%", "%25", StringComparison.Ordinal).Replace("|", "%7C", StringComparison.Ordinal);

        var platform = Normalize(track.Platform);
        var native = track.NativeId?.Trim();
        if (native is not null && Regex.IsMatch(native, @"\A[A-Za-z0-9:._-]{1,256}\z") &&
            native.ToLowerInvariant() is not ("0" or "-1" or "null" or "unknown" or "undefined"))
            return $"{platform}|native|{native}";
        if (NormalizeIsrc(track.Isrc) is { } isrc) return $"{platform}|isrc|{isrc}";
        var duration = double.IsFinite(track.Duration) && track.Duration > 0
            ? Math.Round(track.Duration).ToString("0", CultureInfo.InvariantCulture) : "unknown";
        return string.Join('|', platform, "metadata", Normalize(track.Title), Normalize(track.Artist), duration, Normalize(track.Album));
    }

    public static string? NormalizeIsrc(string? value)
    {
        var normalized = value?.Trim().Replace("-", "", StringComparison.Ordinal).ToUpperInvariant();
        return normalized is not null && Regex.IsMatch(normalized, @"\A[A-Z]{2}[A-Z0-9]{3}[0-9]{7}\z") ? normalized : null;
    }

    public static string DocumentHash(LyricDocument document) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { document.Lines, document.Offset }))).ToLowerInvariant();

    public static void WriteAtomically(string file, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, file, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
