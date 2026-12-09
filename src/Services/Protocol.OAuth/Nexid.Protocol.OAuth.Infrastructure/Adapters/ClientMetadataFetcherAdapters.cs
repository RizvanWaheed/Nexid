using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using Microsoft.Extensions.Options;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Options;

namespace Nexid.Protocol.OAuth.Infrastructure.Adapters;

/// <summary>
/// Fetches client ID metadata documents safely: https only, no redirects, a size and time limit, and every address the
/// host resolves to is checked before connecting — private, loopback, link-local, unique-local, multicast and
/// unspecified addresses are refused (SSRF), so a document URL cannot reach internal services.
/// </summary>
public sealed class ClientMetadataFetcherAdapters(IOptions<ClientRegistrationOptions> options) : IClientMetadataFetcherAbstractions, IDisposable
{
    private readonly Lazy<HttpClient> http = new(() => Create(options.Value));

    public async Task<string> FetchAsync(Uri url, CancellationToken ct)
    {
        if (url.Scheme != Uri.UriSchemeHttps) throw new InvalidOperationException("the URL must be https");
        var settings = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(settings.MetadataDocumentTimeout);
        HttpResponseMessage response;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            response = await http.Value.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new InvalidOperationException("it did not answer in time");
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(ex.InnerException is AddressRefusedException refused ? refused.Message : "it could not be reached");
        }

        using (response)
        {
            if ((int)response.StatusCode is >= 300 and < 400) throw new InvalidOperationException("redirects are not followed");
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"it answered {(int)response.StatusCode}");
            if (response.Content.Headers.ContentType?.MediaType is { } type && !type.Contains("json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("it is not JSON");
            if (response.Content.Headers.ContentLength > settings.MetadataDocumentMaxBytes) throw new InvalidOperationException("it is too large");

            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            var buffer = new byte[settings.MetadataDocumentMaxBytes + 1];
            var read = 0;
            int n;
            while (read < buffer.Length && (n = await stream.ReadAsync(buffer.AsMemory(read), timeout.Token)) > 0) read += n;
            if (read > settings.MetadataDocumentMaxBytes) throw new InvalidOperationException("it is too large");
            return System.Text.Encoding.UTF8.GetString(buffer, 0, read);
        }
    }

    private static HttpClient Create(ClientRegistrationOptions settings)
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            ConnectCallback = async (context, ct) =>
            {
                var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
                var allowed = addresses.Where(a => settings.AllowPrivateNetworks || IsPublic(a)).ToList();
                if (allowed.Count == 0) throw new AddressRefusedException("its host resolves only to private or reserved addresses");
                var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(allowed[0], context.DnsEndPoint.Port, ct);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            },
        };
        var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Nexid-ClientMetadata/1.0");
        return client;
    }

    /// <summary>A globally routable unicast address (not private, loopback, link-local, unique-local, CGNAT, multicast or unspecified).</summary>
    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.None)) return false;
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return !(b[0] == 10 || b[0] == 0 || b[0] >= 224                 // private, "this network", multicast and reserved
                     || (b[0] == 172 && b[1] is >= 16 and <= 31)
                     || (b[0] == 192 && b[1] == 168)
                     || (b[0] == 169 && b[1] == 254)                       // link-local (cloud metadata services)
                     || (b[0] == 100 && b[1] is >= 64 and <= 127)          // carrier-grade NAT
                     || (b[0] == 192 && b[1] == 0 && b[2] == 0)
                     || (b[0] == 198 && b[1] is 18 or 19));                // benchmarking
        }
        if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast || address.IsIPv6UniqueLocal) return false;
        var bytes = address.GetAddressBytes();
        return !(bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0d && bytes[3] == 0xb8); // documentation
    }

    public void Dispose()
    {
        if (http.IsValueCreated) http.Value.Dispose();
    }

    private sealed class AddressRefusedException(string message) : Exception(message);
}
