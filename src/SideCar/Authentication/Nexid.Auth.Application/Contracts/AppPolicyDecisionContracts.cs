namespace Nexid.Auth.Contracts;

/// <summary>
/// Decision of the policy decision point (App Registry) for one sign-in to one application, plus the claims to release.
/// Every protocol service (OIDC, OAuth, SAML, WS-Federation, RADIUS, LDAP) enforces the same decision.
/// </summary>
public sealed record AppPolicyDecisionContracts(string Outcome, string? Reason, ApplicationInfoDtoContracts Application, UserDtoContracts? User,
    IReadOnlyList<ResolvedClaimContracts> Claims, IReadOnlyList<string> Roles, IReadOnlyList<string> Groups)
{
    public bool IsAllowed => Outcome == PolicyOutcomesContracts.Allow;
}
