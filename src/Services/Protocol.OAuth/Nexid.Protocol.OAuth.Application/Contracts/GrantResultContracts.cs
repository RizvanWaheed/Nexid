using Nexid.Auth.Contracts;

namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>Either a fresh policy decision to re-issue tokens from, or an OAuth error.</summary>
public sealed record GrantResultContracts(AppPolicyDecisionContracts? Decision, string? Error, string? ErrorDescription)
{
    public static GrantResultContracts Fail(string error, string description) => new(null, error, description);
}
