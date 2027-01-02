using System.Globalization;
using System.Text;
using System.Text.Json;

namespace NotchMuse.Core;

public sealed class AppAnalytics(
    string appVersion,
    Func<Guid> getOrCreateId,
    bool isEnabled = true,
    bool isAuditMode = false,
    bool isTestMode = false) : IDisposable
{
    public const string ApiKey = "phc_BrVaMmLTntrPQqULx5tdJqpxDCRH75Kq2PQbB56kw25u";
    public const string Endpoint = "https://notchmuse.com/t/capture/";

    private HttpClient? client;
    private bool enabled = isEnabled;
    private bool disposed;

    public bool IsEnabled
    {
        get => enabled && !isAuditMode && !isTestMode && !disposed;
        set
        {
            enabled = value;
            if (!value) client?.CancelPendingRequests();
        }
    }

    public static string? BuildPayload(string eventName, Guid anonymousId, string appVersion,
        IReadOnlyDictionary<string, object>? properties = null)
    {
        var fields = BuildProperties(eventName, appVersion, properties);
        return fields is null ? null : SerializePayload(eventName, anonymousId, fields);
    }

    private static Dictionary<string, object>? BuildProperties(string eventName, string appVersion,
        IReadOnlyDictionary<string, object>? properties)
    {
        var fields = new Dictionary<string, object>
        {
            ["platform"] = "windows",
            ["app_version"] = appVersion,
            ["os_version"] = Environment.OSVersion.Version.ToString(),
            ["locale"] = CultureInfo.CurrentCulture.Name,
            ["$geoip_disable"] = true,
            ["$process_person_profile"] = false
        };

        // Event values come from built-in identifiers at the call sites.
        switch (eventName)
        {
            case "app_launched":
                Copy<bool>("is_first_launch");
                break;
            case "player_active":
                Copy<string>("player_name");
                break;
            case "lyrics_match_result":
                Copy<string>("outcome");
                Copy<string>("provider");
                Copy<int>("latency_ms");
                Copy<string>("player_name");
                break;
            case "display_mode_changed":
                Copy<string>("mode");
                break;
            case "feature_used":
                Copy<string>("feature");
                break;
            case "app_active_heartbeat":
            case "update_checked":
            case "announcement_opened":
            case "support_window_opened":
                break;
            default:
                return null;
        }
        return fields;

        void Copy<T>(string key)
        {
            if (properties is not null && properties.TryGetValue(key, out var value) && value is T typed)
                fields[key] = typed;
        }
    }

    private static string SerializePayload(string eventName, Guid anonymousId, Dictionary<string, object> fields) =>
        JsonSerializer.Serialize(new
        {
            api_key = ApiKey,
            @event = eventName,
            distinct_id = $"win_{anonymousId:D}",
            properties = fields
        });

    public async Task CaptureAsync(string eventName, IReadOnlyDictionary<string, object>? properties = null)
    {
        if (!IsEnabled || BuildProperties(eventName, appVersion, properties) is not { } fields) return;

        var payload = SerializePayload(eventName, getOrCreateId(), fields);
        client ??= new HttpClient(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(8)
        };

        try
        {
            using var content = new StringContent(payload, Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(Endpoint, content).ConfigureAwait(false);
        }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }
    }

    public void Dispose()
    {
        disposed = true;
        client?.Dispose();
        client = null;
    }
}
