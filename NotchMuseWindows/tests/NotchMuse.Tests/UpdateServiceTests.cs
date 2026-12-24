using System.Net;
using System.Net.Http;
using System.Text.Json;
using NotchMuse.App;
using Xunit;

namespace NotchMuse.Tests;

public sealed class UpdateServiceTests
{
    private const string Feed = """
        {
          "id": "v0.9.3",
          "title_zh": "最新公告",
          "title_en": "Latest announcement",
          "url": "https://notchmuse.com/releases/v0.9.3/NotchMuse.html",
          "enabled": true,
          "items": [
            { "id": "v9.0.0", "kind": "notice" },
            { "id": "notice", "kind": "release" },
            {
              "id": "v0.9.3",
              "kind": "release",
              "title_zh": "更新",
              "title_en": "Update",
              "body_zh": "• 新功能\n\n- 修复",
              "body_en": "• New feature\n\n- Fix"
            },
            { "id": "v0.9.2", "kind": "release" }
          ]
        }
        """;

    [Theory]
    [InlineData(false, "更新", "• 新功能\n\n- 修复")]
    [InlineData(true, "Update", "• New feature\n\n- Fix")]
    public void ParsesLocalizedReleaseFromAnnouncementItems(bool english, string title, string body)
    {
        using var json = JsonDocument.Parse(Feed);
        var release = UpdateService.ParseAnnouncementReleaseJson(json.RootElement, english);
        Assert.NotNull(release);
        Assert.Equal("v0.9.3", release.TagName);
        Assert.Equal(title, release.Name);
        Assert.Equal(body, release.Body);
        Assert.Equal("https://notchmuse.com/releases/v0.9.3/NotchMuse.html", release.HtmlUrl);
        Assert.Equal("https://dl.notchmuse.com/latest/NotchMuse-Windows-Setup.exe", release.DownloadUrl);
    }

    [Fact]
    public void UsesSecureDownloadOverrideAndFallsBackToOtherLanguage()
    {
        using var json = JsonDocument.Parse("""
            {
              "windows_download_url": "https://example.com/root.exe",
              "items": [
                { "kind": "release", "id": "0.9.3", "title_zh": "更新", "body_zh": "修复",
                  "windows_download_url": "https://example.com/setup.exe" }
              ]
            }
            """);
        var release = UpdateService.ParseAnnouncementReleaseJson(json.RootElement, english: true);
        Assert.NotNull(release);
        Assert.Equal("0.9.3", release.TagName);
        Assert.Equal("更新", release.Name);
        Assert.Equal("修复", release.Body);
        Assert.Equal("https://example.com/setup.exe", release.DownloadUrl);
    }

    [Theory]
    [InlineData("https://example.com/root.exe", "https://example.com/root.exe")]
    [InlineData("http://example.com/root.exe", UpdateService.DirectWindowsSetupUrl)]
    public void RootReleaseSupportsOnlySecureDownloads(string url, string expected)
    {
        using var json = JsonDocument.Parse($$"""{"id":"0.9.3","windows_download_url":"{{url}}"}""");
        var release = UpdateService.ParseAnnouncementReleaseJson(json.RootElement);
        Assert.NotNull(release);
        Assert.Equal("NotchMuse 0.9.3", release.Name);
        Assert.Equal(expected, release.DownloadUrl);
    }

    [Fact]
    public async Task ValidFeedSkipsGitHub()
    {
        using var handler = new FakeHandler(request => new(HttpStatusCode.OK) { Content = new StringContent(Feed) });
        using var client = new HttpClient(handler);
        var checks = 0;
        var release = await new UpdateService(client, () => checks++).GetLatestAsync(CancellationToken.None, english: true);
        Assert.Equal(1, checks);
        Assert.Equal("Update", release?.Name);
        Assert.Equal("notchmuse.com", Assert.Single(handler.Hosts));
    }

    [Theory]
    [InlineData("network")]
    [InlineData("status")]
    [InlineData("invalid-version")]
    [InlineData("malformed-json")]
    public async Task FallsBackToGitHubWhenFeedCannotProvideRelease(string failure)
    {
        using var handler = new FakeHandler(request =>
        {
            if (request.RequestUri!.Host == "api.github.com")
                return new(HttpStatusCode.OK) { Content = new StringContent("""{"tag_name":"v0.9.4"}""") };
            return failure switch
            {
                "network" => throw new HttpRequestException(),
                "status" => new(HttpStatusCode.ServiceUnavailable),
                "invalid-version" => new(HttpStatusCode.OK) { Content = new StringContent("""{"id":"notice"}""") },
                _ => new(HttpStatusCode.OK) { Content = new StringContent("{") }
            };
        });
        using var client = new HttpClient(handler);
        var release = await new UpdateService(client).GetLatestAsync(CancellationToken.None);
        Assert.Equal("v0.9.4", release?.TagName);
        Assert.Equal(new[] { "notchmuse.com", "api.github.com" }, handler.Hosts);
    }

    [Fact]
    public async Task UsesFirstAnnouncementBodyAsHighlights()
    {
        using var handler = new FakeHandler(_ => new(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {"id":"v0.9.3","title_en":"Update","items":[
                  {"kind":"release","body_zh":"• 新功能\n\n- 修复","body_en":"• New feature\n\n- Fix"}]}
                """)
        });
        using var client = new HttpClient(handler);
        var announcement = await new UpdateService(client).GetAnnouncementAsync(CancellationToken.None);
        Assert.Equal(new[] { "新功能", "修复" }, announcement.HighlightsZh);
        Assert.Equal(new[] { "New feature", "Fix" }, announcement.HighlightsEn);
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Hosts { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Hosts.Add(request.RequestUri!.Host);
            Assert.Contains("NotchMuse-Windows", request.Headers.UserAgent.ToString());
            return Task.FromResult(respond(request));
        }
    }
}
