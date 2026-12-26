using System.Net;
using System.Net.Sockets;

namespace NotchMuse.Sources;

public sealed class ResilientHttpHandler : HttpMessageHandler
{
    private static readonly string[] DirectPreferredDomains =
        ["163.com", "qq.com", "kugou.com", "qishui.com", "douyin.com", "notchmuse.com"];

    private readonly HttpMessageInvoker directInvoker;
    private readonly HttpMessageInvoker proxyInvoker;
    private readonly Func<Uri, bool> hasSystemProxy;
    private readonly TimeSpan firstLegTimeout;

    public ResilientHttpHandler() : this(CreateHandler(useProxy: false), CreateHandler(useProxy: true),
        HasSystemProxy) { }

    internal ResilientHttpHandler(HttpMessageHandler direct, HttpMessageHandler proxy,
        Func<Uri, bool> hasSystemProxy, TimeSpan? firstLegTimeout = null)
    {
        directInvoker = new(direct);
        proxyInvoker = new(proxy);
        this.hasSystemProxy = hasSystemProxy;
        this.firstLegTimeout = firstLegTimeout ?? TimeSpan.FromSeconds(3.5);
    }

    public static HttpClient CreateClient(TimeSpan? timeout = null) =>
        new(new ResilientHttpHandler(), disposeHandler: true) { Timeout = timeout ?? TimeSpan.FromSeconds(12) };

    public static bool IsDirectPreferredHost(string host) => DirectPreferredDomains.Any(domain =>
        host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));

    private static bool HasSystemProxy(Uri uri)
    {
        var settings = HttpClient.DefaultProxy;
        return settings.GetProxy(uri) is { } proxy && !settings.IsBypassed(uri) && !Uri.Equals(proxy, uri);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var uri = request.RequestUri!;
        if (!hasSystemProxy(uri)) return await directInvoker.SendAsync(request, ct).ConfigureAwait(false);

        var (primary, fallback) = IsDirectPreferredHost(uri.Host)
            ? (directInvoker, proxyInvoker) : (proxyInvoker, directInvoker);
        var body = request.Content is { } content
            ? await content.ReadAsByteArrayAsync(ct).ConfigureAwait(false) : null;

        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(firstLegTimeout);
            var response = await SendCopyAsync(primary, request, body, deadline.Token).ConfigureAwait(false);
            if (response.StatusCode is not (HttpStatusCode.ProxyAuthenticationRequired or
                HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout))
                return response;
            response.Dispose();
        }
        catch (Exception e) when (!ct.IsCancellationRequested && e is HttpRequestException or OperationCanceledException)
        {
        }
        ct.ThrowIfCancellationRequested();
        return await SendCopyAsync(fallback, request, body, ct).ConfigureAwait(false);
    }

    private static async Task<HttpResponseMessage> SendCopyAsync(HttpMessageInvoker invoker,
        HttpRequestMessage request, byte[]? body, CancellationToken ct)
    {
        using var copy = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Version = request.Version,
            VersionPolicy = request.VersionPolicy
        };
        foreach (var header in request.Headers)
            copy.Headers.TryAddWithoutValidation(header.Key, header.Value);
        foreach (var option in request.Options)
            copy.Options.Set(new HttpRequestOptionsKey<object?>(option.Key), option.Value);

        if (body is not null)
        {
            copy.Content = new ByteArrayContent(body);
            foreach (var header in request.Content!.Headers)
                copy.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return await invoker.SendAsync(copy, ct).ConfigureAwait(false);
    }

    private static SocketsHttpHandler CreateHandler(bool useProxy) => new()
    {
        UseProxy = useProxy,
        AutomaticDecompression = DecompressionMethods.All,
        UseCookies = false,
        ConnectTimeout = TimeSpan.FromMilliseconds(2500),
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        PooledConnectionIdleTimeout = TimeSpan.FromSeconds(45),
        ConnectCallback = ConnectAsync
    };

    private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken ct)
    {
        var endpoint = context.DnsEndPoint;
        var addresses = await Dns.GetHostAddressesAsync(endpoint.Host, ct).ConfigureAwait(false);
        SocketException? lastError = null;
        foreach (var address in addresses.OrderBy(address => address.AddressFamily != AddressFamily.InterNetwork))
        {
            ct.ThrowIfCancellationRequested();
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                socket.NoDelay = true;
                await socket.ConnectAsync(address, endpoint.Port, ct).ConfigureAwait(false);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (SocketException error)
            {
                socket.Dispose();
                lastError = error;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        ct.ThrowIfCancellationRequested();
        throw lastError ?? new SocketException((int)SocketError.HostNotFound);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            directInvoker.Dispose();
            proxyInvoker.Dispose();
        }
        base.Dispose(disposing);
    }
}
