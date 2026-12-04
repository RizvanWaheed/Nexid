using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Domain;

/// <summary>
/// A named set of permissions (NIST RBAC "role"). A role may inherit other roles (hierarchical RBAC): holding
/// <c>finance-manager</c> that inherits <c>finance-clerk</c> grants the permissions of both.
/// </summary>
public sealed class Role : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }

    /// <summary>Unique slug, e.g. <c>finance-manager</c>.</summary>
    public required string Name { get; set; }
    public string? DisplayName { get; set; }
    public string? Description { get; set; }

    /// <summary>Permissions as <c>resourceType:action</c>, with <c>*</c> wildcards (<c>invoice:*</c>, <c>*:read</c>).</summary>
    public List<string> Permissions { get; set; } = [];

    /// <summary>Names of the roles whose permissions this role also grants (junior roles).</summary>
    public List<string> Inherits { get; set; } = [];

    /// <summary>Highest scope at which the role may be assigned (<c>/</c> = anywhere).</summary>
    public string AssignableScope { get; set; } = "/";

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
