namespace Nexid.Bio.Security;

/// <summary>Sends discovery and JWKS requests for the public issuer host to an internal address (same path and query).</summary>
public sealed class AuthorityRewriteHandlerSecurity(Uri authority, Uri backchannel) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.RequestUri is { } uri && Uri.Compare(uri, authority, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0)
            request.RequestUri = new UriBuilder(uri) { Scheme = backchannel.Scheme, Host = backchannel.Host, Port = backchannel.Port }.Uri;
        return base.SendAsync(request, ct);
    }
}
