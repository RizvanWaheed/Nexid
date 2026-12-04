using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Domain;

/// <summary>A service provider that received an assertion within a Nexid session (needed for Single Logout).</summary>
public sealed class SamlParticipation : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid SessionId { get; set; }
    public Guid UserId { get; set; }
    public Guid ServiceProviderId { get; set; }
    public required string NameId { get; set; }
    public required string NameIdFormat { get; set; }
    public required string SessionIndex { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
