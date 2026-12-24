using System.Net.Http;
using System.Text.Json;
using NotchMuse.Core;
using Xunit;

namespace NotchMuse.Tests;

public class FeedbackSubmissionTests
{
    [Theory]
    [InlineData("0.9.4-preview.57", "0.9.4-preview.57")]
    [InlineData("", "0.9")]
    [InlineData("invalid version", "0.9")]
    [InlineData("0.9\r\nOther: value", "0.9")]
    public async Task CreatesPostRequestWithRequiredHeadersAndPayload(string version, string safeVersion)
    {
        using var request = FeedbackSubmission.CreateRequest("test", "QQ", "positive", true, version, "diagnostics");
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(FeedbackSubmission.Endpoint, request.RequestUri);
        Assert.Equal("https://notchmuse.com", Assert.Single(request.Headers.GetValues("Origin")));
        Assert.Equal("https://notchmuse.com/windows/", request.Headers.Referrer?.AbsoluteUri);
        Assert.Equal($"NotchMuse-Windows/{safeVersion}", request.Headers.UserAgent.ToString());
        Assert.NotNull(request.Content);
        Assert.Equal("application/json", request.Content.Headers.ContentType?.MediaType);
        var bytes = await request.Content.ReadAsByteArrayAsync();
        Assert.Equal(FeedbackSubmission.Build("test", "QQ", "positive", true, "diagnostics"), bytes);
    }

    [Theory]
    [InlineData("feature_request", false, "zh-Hans")]
    [InlineData("missing_lyrics", true, "en")]
    [InlineData("wrong_lyrics_match", false, "zh-Hans")]
    [InlineData("positive", true, "en")]
    public void BuildsWindowsPayload(string type, bool english, string language)
    {
        using var json = JsonDocument.Parse(FeedbackSubmission.Build("test", "User@Example.COM", type, english));
        var data = json.RootElement;
        Assert.Equal("https://notchmuse.com/api/tools/feedback", FeedbackSubmission.Endpoint.AbsoluteUri);
        Assert.Equal("windows_app", data.GetProperty("tool_name").GetString());
        Assert.Equal("/windows/", data.GetProperty("source_page").GetString());
        Assert.Equal("https://notchmuse.com/windows/", data.GetProperty("page_url").GetString());
        Assert.Equal("floating", data.GetProperty("placement").GetString());
        Assert.Equal("", data.GetProperty("search_state").GetString());
        Assert.Equal(language, data.GetProperty("lang").GetString());
        Assert.Equal(type, data.GetProperty("feedback_type").GetString());
        Assert.Equal("user@example.com", data.GetProperty("contact_email").GetString());
        Assert.Equal("test", data.GetProperty("message").GetString());
    }

    [Theory]
    [InlineData("12345678")]
    [InlineData("wx_user")]
    [InlineData("a@b.c")]
    public void RetainsOtherContacts(string contact)
    {
        using var json = JsonDocument.Parse(FeedbackSubmission.Build("test", contact, "invalid", false));
        var data = json.RootElement;
        Assert.Equal("feature_request", data.GetProperty("feedback_type").GetString());
        Assert.Equal("", data.GetProperty("contact_email").GetString());
        Assert.Equal($"test\n[Contact: {contact}]", data.GetProperty("message").GetString());
    }

    [Fact]
    public void CleansAndLimitsFinalMessage()
    {
        using var json = JsonDocument.Parse(FeedbackSubmission.Build("a\0b\u001b" + new string('z', 997) + "😀more", "", "positive", true, "diagnostics"));
        Assert.Equal("ab" + new string('z', 997), json.RootElement.GetProperty("message").GetString());
        using var withInfo = JsonDocument.Parse(FeedbackSubmission.Build("test", "QQ", "positive", true, "v1\r\n" + new string('x', 1200)));
        var message = withInfo.RootElement.GetProperty("message").GetString();
        Assert.StartsWith("test\n[Contact: QQ]\nv1", message);
        Assert.Equal(1000, message!.Length);
        Assert.DoesNotContain('\r', message);
    }
}
