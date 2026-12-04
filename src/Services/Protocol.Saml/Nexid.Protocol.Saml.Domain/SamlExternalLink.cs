using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Domain;

/// <summary>Upstream identity (IdP + NameID) linked to a Nexid user.</summary>
public sealed class SamlExternalLink : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid IdentityProviderId { get; set; }
    public required string NameId { get; set; }
    public Guid UserId { get; set; }
    public string? Email { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastUsedAt { get; set; }
}
