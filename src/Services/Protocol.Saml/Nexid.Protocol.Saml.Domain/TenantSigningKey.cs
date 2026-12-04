using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Domain;

/// <summary>Per-tenant IdP/SP signing key. The private key is stored encrypted; inactive keys stay published until they expire.</summary>
public sealed class TenantSigningKey : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string CertificatePem { get; set; }
    public required string ProtectedPrivateKey { get; set; }
    public DateTimeOffset NotAfter { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public bool NeedsRotation(DateTimeOffset now) => NotAfter < now.AddDays(30);
}
