using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Domain;

/// <summary>Projection of OIDC applications owned by the Identity service (from ApplicationChanged events).</summary>
public sealed class ApplicationRef : ITenantOwnedDomain
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public required string DisplayName { get; set; }
    public Guid? OwnerUserId { get; set; }
    public bool Enabled { get; set; } = true;
}
