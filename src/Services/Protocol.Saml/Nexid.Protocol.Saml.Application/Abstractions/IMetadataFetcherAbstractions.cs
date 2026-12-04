namespace Nexid.Protocol.Saml.Application.Abstractions;

public interface IMetadataFetcherAbstractions
{
    /// <summary>Downloads metadata over HTTPS (size- and time-bounded).</summary>
    Task<string> FetchAsync(Uri url, CancellationToken ct);
}
