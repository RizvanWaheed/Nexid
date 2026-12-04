using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.WsFederation.Domain;

public sealed class WsFedSigningKey : ITenantOwnedDomain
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
