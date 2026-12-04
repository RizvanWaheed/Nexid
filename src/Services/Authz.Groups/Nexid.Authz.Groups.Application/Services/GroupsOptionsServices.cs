namespace Nexid.Authz.Groups.Application.Services;

/// <summary><c>Authz:Groups</c>.</summary>
public sealed class GroupsOptionsServices
{
    public const string Section = "Authz:Groups";

    /// <summary>
    /// Also treat the <c>groups</c> property of the subject (e.g. copied from the Nexid token's <c>groups</c> claim by the
    /// enforcement point) as memberships. Only enable when every caller passes verified token claims.
    /// </summary>
    public bool TrustClaimedGroups { get; set; }

    /// <summary>Upper bound of members in one replace or sync call per group.</summary>
    public int MaxMembersPerWrite { get; set; } = 10_000;
}
