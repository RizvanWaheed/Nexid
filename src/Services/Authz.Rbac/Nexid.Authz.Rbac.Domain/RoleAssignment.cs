using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Domain;

/// <summary>
/// "Subject holds role at scope": the subject is a user, a client or a group (every member then holds the role).
/// The assignment applies to every resource at or below <see cref="Scope"/>, until <see cref="ExpiresAt"/>.
/// </summary>
public sealed class RoleAssignment : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }

    /// <summary><c>user:…</c>, <c>client:…</c> or <c>group:…</c>.</summary>
    public required string Subject { get; set; }
    public required string Role { get; set; }
    /// <summary>Hierarchical scope (<c>/</c>, <c>/org/acme</c>, <c>/org/acme/project/42</c>).</summary>
    public string Scope { get; set; } = "/";
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? Reason { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public bool IsActive(DateTimeOffset now) => ExpiresAt is null || ExpiresAt > now;
}
