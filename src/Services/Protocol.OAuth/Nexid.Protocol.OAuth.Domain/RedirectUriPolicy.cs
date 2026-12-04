using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>RFC 6749 §3.1.2 / OAuth 2.0 Security BCP: absolute, fragment-free, HTTPS (loopback HTTP and native custom schemes excepted).</summary>
public static class RedirectUriPolicy
{
    public static void Validate(ApplicationKindDomain kind, IReadOnlyCollection<string> redirectUris, IReadOnlyCollection<string> postLogoutUris)
    {
        if (kind != ApplicationKindDomain.Machine && redirectUris.Count == 0) throw new DomainValidationExceptionDomain("At least one redirect URI is required.");
        if (kind == ApplicationKindDomain.Machine && redirectUris.Count > 0) throw new DomainValidationExceptionDomain("Machine clients do not use redirect URIs.");
        foreach (var uri in redirectUris.Concat(postLogoutUris))
        {
            if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed) || !string.IsNullOrEmpty(parsed.Fragment))
                throw new DomainValidationExceptionDomain($"'{uri}' is not a valid absolute URI without fragment.");
            var custom = kind == ApplicationKindDomain.Native && parsed.Scheme is not ("http" or "https");
            if (parsed.Scheme == Uri.UriSchemeHttp && !parsed.IsLoopback) throw new DomainValidationExceptionDomain($"'{uri}' must use HTTPS (plain HTTP only for loopback).");
            if (parsed.Scheme is not ("http" or "https") && !custom) throw new DomainValidationExceptionDomain($"'{uri}' uses an unsupported scheme.");
        }
    }
}
