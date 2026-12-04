using System.Text;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Infrastructure.Adapters;

public sealed class MetadataFetcherAdapters(IHttpClientFactory factory) : IMetadataFetcherAbstractions
{
    public const string ClientName = "saml-metadata";
    private const int MaxBytes = 2 * 1024 * 1024;

    public async Task<string> FetchAsync(Uri url, CancellationToken ct)
    {
        if (url.Scheme != Uri.UriSchemeHttps) throw new DomainValidationExceptionDomain("Metadata must be fetched over HTTPS.");
        using var client = factory.CreateClient(ClientName);
        using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) throw new DomainValidationExceptionDomain($"The metadata URL returned HTTP {(int)response.StatusCode}.");
        if (response.Content.Headers.ContentLength > MaxBytes) throw new DomainValidationExceptionDomain("The metadata document is too large.");
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[16384];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > MaxBytes) throw new DomainValidationExceptionDomain("The metadata document is too large.");
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
