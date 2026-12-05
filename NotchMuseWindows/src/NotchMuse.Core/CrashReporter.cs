using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NotchMuse.Core;

public static partial class CrashReporter
{
    public const string Endpoint = "https://notchmuse.com/t/crash/";
    private const int MaxPayloadBytes = 32 * 1024;
    private static readonly TimeSpan UploadTimeout = TimeSpan.FromSeconds(8);
    private static readonly object PendingLock = new();

    [GeneratedRegex(@"[A-Za-z]:\\Users\\[^\\\s]+\\", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WindowsHome();

    [GeneratedRegex(@"(/(?:Users|home)/)[^/\s]+/")]
    private static partial Regex UnixHome();

    [GeneratedRegex(@"\A(mac|win)_[A-Za-z0-9-]{8,64}\z")]
    private static partial Regex DistinctId();

    public static string Sanitize(string text) =>
        UnixHome().Replace(WindowsHome().Replace(text, @"<user-dir>\"), "$1<redacted>/");

    public static string BuildPayload(Exception ex, string kind, string appVersion, string osVersion, string arch,
        string? distinctId, bool includeMessage = true)
    {
        var stack = new StackTrace(ex, fNeedFileInfo: true).ToString();
        var frames = stack.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Take(40).Select(frame => Limit(Sanitize(frame), 240)).ToList();
        var record = new Dictionary<string, object>
        {
            ["platform"] = "windows",
            ["kind"] = kind,
            ["exception_type"] = Limit(ex.GetType().FullName ?? ex.GetType().Name, 120),
            ["message"] = includeMessage ? Limit(Sanitize(ex.Message), 500) : "",
            ["app_version"] = Limit(appVersion, 32),
            ["os_version"] = Limit(osVersion, 120),
            ["arch"] = Limit(arch, 32),
            ["timestamp_utc"] = DateTimeOffset.UtcNow,
            ["frames"] = frames
        };
        if (distinctId is not null && DistinctId().IsMatch(distinctId)) record["distinct_id"] = distinctId;

        var payload = JsonSerializer.Serialize(record);
        while (Encoding.UTF8.GetByteCount(payload) > MaxPayloadBytes && frames.Count > 0)
        {
            frames.RemoveAt(frames.Count - 1);
            payload = JsonSerializer.Serialize(record);
        }
        return payload;
    }

    private static string Limit(string text, int length)
    {
        if (text.Length <= length) return text;
        if (char.IsHighSurrogate(text[length - 1])) length--;
        return text[..length];
    }

    public static void WritePendingCrash(string path, string payloadJson)
    {
        lock (PendingLock)
        {
            var temporary = path + $".{Guid.NewGuid():N}.tmp";
            try
            {
                if (Path.GetDirectoryName(path) is { Length: > 0 } directory) Directory.CreateDirectory(directory);
                File.WriteAllText(temporary, payloadJson);
                File.Move(temporary, path, overwrite: true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            finally
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    public static async Task FlushPendingAsync(string path, bool isEnabled, bool isTestOrAuditMode, HttpClient? client = null)
    {
        if (isTestOrAuditMode) return;

        string? payload = null;
        lock (PendingLock)
        {
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists) return;
                if (isEnabled && file.Length <= MaxPayloadBytes) payload = File.ReadAllText(path);
                file.Delete();
            }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }
        }
        if (string.IsNullOrWhiteSpace(payload)) return;

        using var ownedClient = client is null
            ? new HttpClient(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false })
            : null;
        using var timeout = new CancellationTokenSource(UploadTimeout);
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        try
        {
            using var response = await (client ?? ownedClient!).SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
                timeout.Token).ConfigureAwait(false);
        }
        catch (HttpRequestException) { }
        catch (OperationCanceledException) { }
    }
}
