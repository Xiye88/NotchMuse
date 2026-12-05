using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using NotchMuse.Core;
using Xunit;

namespace NotchMuse.Tests;

public sealed class CrashReporterTests
{
    [Fact]
    public void SanitizeRedactsWindowsAndUnixHomeDirectories()
    {
        var value = CrashReporter.Sanitize(@"C:\Users\Alice\AppData\Local\NotchMuse /Users/carlos/Library/Logs/crash.log");

        Assert.Contains(@"<user-dir>\AppData\Local\NotchMuse", value);
        Assert.Contains("/Users/<redacted>/Library", value);
        Assert.DoesNotContain("Alice", value);
        Assert.DoesNotContain("carlos", value);
    }

    [Fact]
    public void BuildPayloadProducesAllowlistedWindowsJson()
    {
        var exception = new InvalidOperationException("private user input");
        var payload = CrashReporter.BuildPayload(exception, "uncaught_exception", "0.9.0", "Windows 11", "X64",
            "win_00000000-0000-4000-8000-000000000001");

        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        Assert.Equal("windows", root.GetProperty("platform").GetString());
        Assert.Equal("uncaught_exception", root.GetProperty("kind").GetString());
        Assert.Equal(typeof(InvalidOperationException).FullName, root.GetProperty("exception_type").GetString());
        Assert.True(root.GetProperty("frames").GetArrayLength() <= 40);
        Assert.True(root.GetProperty("timestamp_utc").GetString() is { Length: > 0 });
        Assert.Equal("win_00000000-0000-4000-8000-000000000001", root.GetProperty("distinct_id").GetString());
    }

    [Fact]
    public async Task TestOrAuditModeLeavesPendingFileAndSendsNothing()
    {
        var path = Path.Combine(Path.GetTempPath(), $"notchmuse-crash-{Guid.NewGuid():N}.json");
        try
        {
            CrashReporter.WritePendingCrash(path, "{\"kind\":\"signal\"}");
            using var handler = new RecordingHandler();
            using var client = new HttpClient(handler);

            await CrashReporter.FlushPendingAsync(path, isEnabled: true, isTestOrAuditMode: true, client);

            Assert.True(File.Exists(path));
            Assert.Empty(handler.Requests);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task DisabledAnalyticsDeletesPendingFileAndSendsNothing()
    {
        var path = Path.Combine(Path.GetTempPath(), $"notchmuse-crash-{Guid.NewGuid():N}.json");
        try
        {
            CrashReporter.WritePendingCrash(path, "{\"kind\":\"signal\"}");
            using var handler = new RecordingHandler();
            using var client = new HttpClient(handler);

            await CrashReporter.FlushPendingAsync(path, isEnabled: false, isTestOrAuditMode: false, client);

            Assert.False(File.Exists(path));
            Assert.Empty(handler.Requests);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task EnabledAnalyticsDeletesPendingFileAndPostsJson()
    {
        var path = Path.Combine(Path.GetTempPath(), $"notchmuse-crash-{Guid.NewGuid():N}.json");
        try
        {
            var payload = CrashReporter.BuildPayload(new InvalidOperationException("failure"), "uncaught_exception",
                "0.9.0", "Windows 11", "X64", "win_00000000-0000-4000-8000-000000000002");
            CrashReporter.WritePendingCrash(path, payload);
            using var handler = new RecordingHandler();
            using var client = new HttpClient(handler);

            await CrashReporter.FlushPendingAsync(path, isEnabled: true, isTestOrAuditMode: false, client);

            Assert.False(File.Exists(path));
            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(CrashReporter.Endpoint, request.RequestUri?.ToString());
            Assert.Equal("application/json", request.ContentType);
            using var document = JsonDocument.Parse(request.Body);
            Assert.Equal("windows", document.RootElement.GetProperty("platform").GetString());
        }
        finally
        {
            File.Delete(path);
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<RecordedRequest> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(new RecordedRequest(request.Method, request.RequestUri, request.Content?.Headers.ContentType?.MediaType,
                request.Content?.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult() ?? ""));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted));
        }
    }

    private sealed record RecordedRequest(HttpMethod Method, Uri? RequestUri, string? ContentType, string Body);
}
