using System.IO;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Net.Http;
using NotchMuse.Core;

namespace NotchMuse.App;

public sealed record ReleaseInfo(string TagName, string Name, string Body, string HtmlUrl, string? DownloadUrl = null);

public sealed record AnnouncementInfo(
    string Id,
    string TitleZh,
    string TitleEn,
    string Url,
    string? SummaryZh = null,
    string? SummaryEn = null,
    IReadOnlyList<string>? HighlightsZh = null,
    IReadOnlyList<string>? HighlightsEn = null);

public sealed class UpdateService(HttpClient client, Action? onUpdateCheck = null)
{
    public const string DirectWindowsSetupUrl = "https://dl.notchmuse.com/latest/NotchMuse-Windows-Setup.exe";
    private static readonly Regex ReleaseTag = new(
        @"\Av?(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)(?:-(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)(?:\.(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*))*)?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?\z",
        RegexOptions.NonBacktracking);
    private const string LatestUrl = "https://api.github.com/repos/Xiye88/NotchMuse/releases/latest";
    private const string AnnouncementFeedUrl = "https://notchmuse.com/announcements.json";
    internal static string CurrentVersion { get; } = typeof(UpdateService).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public static readonly AnnouncementInfo FallbackAnnouncement = new(
        "v0.9.0",
        "v0.9.0 最新版本进展",
        "v0.9.0 Latest Updates",
        "https://github.com/Xiye88/NotchMuse/releases",
        SummaryZh: "NotchMuse for Windows v0.9.0 现已全面拉齐 Mac 端 Vinyl Studio 质感与多源歌词精准度引擎，支持 Win11 任务栏嵌入、顶部悬浮岛与桌面自由悬浮三大模式。",
        SummaryEn: "NotchMuse for Windows v0.9.0 brings Mac-parity Vinyl Studio aesthetics, our high-precision multi-source lyrics engine, and Win11 Taskbar / Top Island / Free Float desktop modes.",
        HighlightsZh:
        [
            "歌词匹配提速 3.6×：多源渐进式早停引擎，实测 100 首命中率 99.0%，纯音乐 0 误匹配",
            "桌面三模式全线双行：Win11 居中任务栏左下角、顶部悬浮岛与自由悬浮均实时响应单/双行切换",
            "自由悬浮更跟手：基于真实歌词胶囊贴边拖拽（直达顶/底边），6 键全图标悬停栏紧贴操控",
            "智能鼠标穿透避让：锁定穿透状态下鼠标移近歌词自动隐藏避让，零遮挡点击后方窗口",
            "自动更新检测已默认开启：有新版时在左下角提醒"
        ],
        HighlightsEn:
        [
            "3.6× faster lyrics lookup with progressive early-exit consensus (99.0% hit rate, 0% instrumental FP)",
            "Full double-line lyrics across Win11 Taskbar bottom-left, Top Island, and Free Float overlays",
            "Smart capsule-edge free dragging right up to top/bottom edges with compact 6-icon hover bar",
            "Auto-dodge click-through: locked lyrics softly fade out on cursor hover so underlying clicks are unobstructed",
            "Automatic update checks enabled by default with instant bottom-left alerts for new releases"
        ]);

    public async Task<AnnouncementInfo> GetAnnouncementAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, AnnouncementFeedUrl);
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("NotchMuse-Windows", "0.9"));
            using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return FallbackAnnouncement;
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return FallbackAnnouncement;
            if (root.TryGetProperty("enabled", out var enabledEl) && enabledEl.ValueKind == JsonValueKind.False)
                return FallbackAnnouncement;

            var items = GetItems(root);
            var first = items.ValueKind == JsonValueKind.Array && items.GetArrayLength() > 0 ? items[0] : default;
            var id = GetStringProp(root, "id") ?? GetStringProp(first, "id") ?? FallbackAnnouncement.Id;
            var titleZh = GetStringProp(root, "title_zh") ?? GetStringProp(first, "title_zh");
            var titleEn = GetStringProp(root, "title_en") ?? GetStringProp(first, "title_en");
            var url = GetStringProp(root, "url") ?? GetStringProp(first, "url") ?? FallbackAnnouncement.Url;
            if (titleZh is null && titleEn is null) return FallbackAnnouncement;

            var bodyZh = GetStringProp(root, "body_zh");
            var bodyEn = GetStringProp(root, "body_en");
            var summaryZh = bodyZh ?? GetStringProp(root, "summary_zh") ?? GetStringProp(first, "body_zh") ?? FallbackAnnouncement.SummaryZh;
            var summaryEn = bodyEn ?? GetStringProp(root, "summary_en") ?? GetStringProp(first, "body_en") ?? FallbackAnnouncement.SummaryEn;
            var highlightsZh = GetStringArrayProp(root, "highlights_zh")
                ?? SplitHighlights(bodyZh ?? GetStringProp(first, "body_zh")) ?? FallbackAnnouncement.HighlightsZh;
            var highlightsEn = GetStringArrayProp(root, "highlights_en")
                ?? SplitHighlights(bodyEn ?? GetStringProp(first, "body_en")) ?? FallbackAnnouncement.HighlightsEn;

            return new AnnouncementInfo(
                id,
                string.IsNullOrWhiteSpace(titleZh) ? titleEn! : titleZh,
                string.IsNullOrWhiteSpace(titleEn) ? titleZh! : titleEn,
                url,
                summaryZh,
                summaryEn,
                highlightsZh,
                highlightsEn);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException or InvalidOperationException)
        {
            return FallbackAnnouncement;
        }
    }

    private static string? GetStringProp(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var el) &&
        el.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(el.GetString()) ? el.GetString() : null;

    private static JsonElement GetItems(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("items", out var items) &&
        items.ValueKind == JsonValueKind.Array ? items : default;

    private static IReadOnlyList<string>? SplitHighlights(string? body)
    {
        var lines = body?.Split('\n').Select(line => line.Trim().TrimStart('•', '-').Trim())
            .Where(line => line.Length > 0).ToArray();
        return lines is { Length: > 0 } ? lines : null;
    }

    private static string? GetHttpsDownload(JsonElement item)
    {
        var value = GetStringProp(item, "windows_download_url");
        return Uri.TryCreate(value, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps ? value : null;
    }

    public static ReleaseInfo? ParseAnnouncementReleaseJson(JsonElement root, bool english = false)
    {
        var item = root;
        var items = GetItems(root);
        if (items.ValueKind == JsonValueKind.Array)
        {
            item = items.EnumerateArray().FirstOrDefault(entry => GetStringProp(entry, "kind") == "release" &&
                GetStringProp(entry, "id") is { } id && ReleaseTag.IsMatch(id));
        }
        var tag = GetStringProp(item, "id");
        if (tag is null || !ReleaseTag.IsMatch(tag)) return null;

        var preferred = english ? "en" : "zh";
        var alternate = english ? "zh" : "en";
        return new ReleaseInfo(tag,
            GetStringProp(item, "title_" + preferred) ?? GetStringProp(item, "title_" + alternate) ?? $"NotchMuse {tag}",
            GetStringProp(item, "body_" + preferred) ?? GetStringProp(item, "body_" + alternate) ?? "",
            GetStringProp(item, "url") ?? GetStringProp(root, "url") ?? "https://notchmuse.com/",
            GetHttpsDownload(item) ?? GetHttpsDownload(root) ?? DirectWindowsSetupUrl);
    }

    private static IReadOnlyList<string>? GetStringArrayProp(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Array) return null;
        var list = new List<string>();
        foreach (var item in el.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                var s = item.GetString();
                if (!string.IsNullOrWhiteSpace(s)) list.Add(s.Trim());
            }
        }
        return list.Count > 0 ? list : null;
    }

    public async Task<ReleaseInfo?> GetLatestAsync(CancellationToken cancellationToken, bool english = false)
    {
        onUpdateCheck?.Invoke();
        try
        {
            using var feedRequest = new HttpRequestMessage(HttpMethod.Get, AnnouncementFeedUrl);
            feedRequest.Headers.UserAgent.Add(FeedbackSubmission.CreateUserAgent(CurrentVersion));
            using var feedResponse = await client.SendAsync(feedRequest, cancellationToken).ConfigureAwait(false);
            if (feedResponse.IsSuccessStatusCode)
            {
                await using var feedStream = await feedResponse.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                using var feed = await JsonDocument.ParseAsync(feedStream, cancellationToken: cancellationToken).ConfigureAwait(false);
                if (ParseAnnouncementReleaseJson(feed.RootElement, english) is { } release) return release;
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested &&
            ex is HttpRequestException or IOException or JsonException or OperationCanceledException)
        {
            // The GitHub release endpoint remains available as a fallback.
        }
        cancellationToken.ThrowIfCancellationRequested();

        using var request = new HttpRequestMessage(HttpMethod.Get, LatestUrl);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("NotchMuse-Windows", "0.9"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) return null;
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParseReleaseJson(document.RootElement);
    }

    public static ReleaseInfo ParseReleaseJson(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("Release payload is not a JSON object.");

        var tag = root.TryGetProperty("tag_name", out var tagEl) && tagEl.ValueKind == JsonValueKind.String ? tagEl.GetString() ?? "" : "";
        if (string.IsNullOrWhiteSpace(tag))
            throw new JsonException("Release payload missing tag_name.");

        var name = root.TryGetProperty("name", out var nameEl) && nameEl.ValueKind == JsonValueKind.String ? nameEl.GetString() ?? "" : "";
        var body = root.TryGetProperty("body", out var bodyEl) && bodyEl.ValueKind == JsonValueKind.String ? bodyEl.GetString() ?? "" : "";
        var htmlUrl = root.TryGetProperty("html_url", out var urlEl) && urlEl.ValueKind == JsonValueKind.String ? urlEl.GetString() ?? "" : "";
        string? downloadUrl = null;

        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        {
            string? setupAsset = null;
            string? portableZip = null;
            string? portableAsset = null;
            foreach (var asset in assets.EnumerateArray())
            {
                if (asset.ValueKind != JsonValueKind.Object) continue;
                var assetName = asset.TryGetProperty("name", out var an) && an.ValueKind == JsonValueKind.String ? an.GetString() ?? "" : "";
                var browserUrl = asset.TryGetProperty("browser_download_url", out var bu) && bu.ValueKind == JsonValueKind.String ? bu.GetString() : null;
                if (string.IsNullOrWhiteSpace(browserUrl)) continue;
                if (assetName.Equals("NotchMuse-Windows-Setup.exe", StringComparison.OrdinalIgnoreCase))
                {
                    setupAsset = browserUrl;
                    break;
                }
                if (assetName.Equals("NotchMuse-Windows-win-x64-portable.zip", StringComparison.OrdinalIgnoreCase))
                    portableZip ??= browserUrl;
                else if (assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    if (assetName.Contains("Setup", StringComparison.OrdinalIgnoreCase))
                        setupAsset ??= browserUrl;
                    else if (assetName.Contains("Windows", StringComparison.OrdinalIgnoreCase) || assetName.Contains("win-x64", StringComparison.OrdinalIgnoreCase))
                        portableAsset ??= browserUrl;
                }
            }
            downloadUrl = setupAsset ?? portableZip ?? portableAsset;
        }

        return new ReleaseInfo(tag, name, body, htmlUrl, downloadUrl);
    }

    public static bool IsNewer(string current, ReleaseInfo latest) => VersionComparison.Compare(current, latest.TagName) < 0;
}
