using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.WsFederation.Domain;

/// <summary>RP that received a token in a Nexid session; notified with wsignoutcleanup1.0 on sign-out.</summary>
public sealed class WsFedParticipation : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid SessionId { get; set; }
    public Guid UserId { get; set; }
    public Guid RelyingPartyId { get; set; }
    public required string ReplyUrl { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
