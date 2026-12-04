using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Domain;

/// <summary>
/// Front-channel Single Logout in progress: the browser is walked through every other participating SP, then the
/// originating SP receives its LogoutResponse (or the portal its return URL).
/// </summary>
public sealed class SamlLogoutChain : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid? OriginServiceProviderId { get; set; }
    public string? OriginRequestId { get; set; }
    public string? OriginRelayState { get; set; }
    public string? ReturnUrl { get; set; }
    public List<Guid> Pending { get; set; } = [];
    public string? CurrentRequestId { get; set; }
    public bool Partial { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
