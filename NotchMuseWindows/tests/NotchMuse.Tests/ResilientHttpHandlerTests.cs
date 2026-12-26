using System.Net;
using System.Net.Http;
using NotchMuse.Core;
using NotchMuse.Sources;
using Xunit;

namespace NotchMuse.Tests;

public sealed class ResilientHttpHandlerTests
{
    [Theory]
    [InlineData("notchmuse.com", true, false)]
    [InlineData("dl.notchmuse.com", true, true)]
    [InlineData("evilnotchmuse.com", false, false)]
    [InlineData("music.163.com", true, false)]
    [InlineData("u.y.qq.com", true, true)]
    [InlineData("lrclib.net", false, false)]
    [InlineData("lrclib.net", false, true)]
    public async Task ResilientHttpHandlerPrefersDirectForDomesticHostsAndFallsBackOnFailure(
        string host, bool domestic, bool timesOut)
    {
        Assert.Equal(domestic, ResilientHttpHandler.IsDirectPreferredHost(host));
        var uri = new Uri($"https://{host}/fixture");
        var calls = new List<(bool Direct, HttpRequestMessage Request)>();
        var failPrimary = false;
        async Task<HttpResponseMessage> Reply(bool direct, HttpRequestMessage request, CancellationToken ct)
        {
            calls.Add((direct, request));
            Assert.Equal(uri, request.RequestUri);
            Assert.Equal(failPrimary ? HttpMethod.Post : HttpMethod.Get, request.Method);
            if (failPrimary)
            {
                Assert.Equal(HttpVersion.Version20, request.Version);
                Assert.Equal(HttpVersionPolicy.RequestVersionExact, request.VersionPolicy);
                Assert.Equal("fixture", Assert.Single(request.Headers.GetValues("X-Request")));
                Assert.Equal("fixture", Assert.Single(request.Content!.Headers.GetValues("X-Body")));
                Assert.Equal("title=Song", await request.Content.ReadAsStringAsync());
            }

            if (failPrimary && direct == domestic)
            {
                if (timesOut) await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                throw new HttpRequestException("Simulated route failure");
            }

            ct.ThrowIfCancellationRequested();
            return new(HttpStatusCode.OK);
        }

        using var client = new HttpClient(new ResilientHttpHandler(new Handler((r, ct) => Reply(true, r, ct)),
            new Handler((r, ct) => Reply(false, r, ct)), _ => true, TimeSpan.FromMilliseconds(250)));
        using var first = await client.GetAsync(uri);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(domestic, Assert.Single(calls).Direct);

        calls.Clear();
        failPrimary = true;
        using var post = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new StringContent("title=Song")
        };
        post.Headers.Add("X-Request", "fixture");
        post.Content.Headers.Add("X-Body", "fixture");
        using var result = await client.SendAsync(post);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Collection(calls,
            primary => { Assert.Equal(domestic, primary.Direct); Assert.NotSame(post, primary.Request); },
            fallback => { Assert.NotEqual(domestic, fallback.Direct); Assert.NotSame(post, fallback.Request); });
        Assert.NotSame(calls[0].Request, calls[1].Request);
    }

    [Fact]
    public async Task RateLimitedFeedbackIsReturnedWithoutResubmission()
    {
        using var client = new HttpClient(new ResilientHttpHandler(
            new Handler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests))),
            new Handler((_, _) => throw new InvalidOperationException("Unexpected proxy retry")), _ => true));
        using var response = await client.PostAsync(FeedbackSubmission.Endpoint, new StringContent("test"));
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task NoSystemProxyUsesDirectOnlyEvenOnFailure()
    {
        var directCalls = 0;
        using var client = new HttpClient(new ResilientHttpHandler(new Handler((_, _) =>
        {
            directCalls++;
            throw new HttpRequestException("Simulated direct failure");
        }), new Handler((_, _) => throw new InvalidOperationException("Unexpected proxy request")), _ => false));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("https://lrclib.net/fixture"));
        Assert.Equal(1, directCalls);
    }

    [Fact]
    public async Task CancellationOfPrimaryByCallerSkipsFallback()
    {
        using var cancellation = new CancellationTokenSource();
        using var client = new HttpClient(new ResilientHttpHandler(new Handler((_, ct) =>
        {
            cancellation.Cancel();
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }), new Handler((_, _) => throw new InvalidOperationException("Unexpected fallback request")), _ => true));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.GetAsync("https://music.163.com/fixture", cancellation.Token));
    }

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> reply)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            reply(request, cancellationToken);
    }
}
