namespace Nexid.Protocol.OAuth.Application.Abstractions;

/// <summary>
/// Fetches a client ID metadata document: https only, no redirects, size and time limits, and (unless allowed for
/// development) never from a private, loopback or link-local address, checked after DNS resolution (SSRF).
/// </summary>
public interface IClientMetadataFetcherAbstractions
{
    /// <summary>The document's JSON text; throws <see cref="InvalidOperationException"/> with a reason the client can be told.</summary>
    Task<string> FetchAsync(Uri url, CancellationToken ct);
}
