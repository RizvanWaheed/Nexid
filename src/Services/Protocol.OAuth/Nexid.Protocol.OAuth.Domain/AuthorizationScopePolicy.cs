using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>Which scopes of the authorization services (src/Services/Authz.*) a client may be allowed to request.</summary>
public static class AuthorizationScopePolicy
{
    /// <summary>
    /// <c>authz.check</c>: decisions · <c>authz.read</c>: read configuration · <c>authz.admin</c>: manage it ·
    /// <c>authz.entitlements</c>: entitlement claims in the client's tokens (token or cache delivery).
    /// </summary>
    public static readonly IReadOnlyList<string> Allowed = ["authz.check", "authz.read", "authz.admin", "authz.entitlements"];

    public static void Validate(IReadOnlyCollection<string>? scopes)
    {
        var unknown = (scopes ?? []).Where(s => !Allowed.Contains(s)).ToList();
        if (unknown.Count > 0)
            throw new DomainValidationExceptionDomain($"Unknown authorization scope(s): {string.Join(", ", unknown)}. Use {string.Join(", ", Allowed)}.");
    }
}
