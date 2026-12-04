using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>Link between an application (App Registry) and its OAuth 2.0 / OIDC client registration.</summary>
public sealed class OAuthClient : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ApplicationId { get; set; }
    public required string ClientId { get; set; }
    public ApplicationKindDomain Kind { get; set; }
    public required string OpenIddictApplicationId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Confidential clients authenticate with a secret (web back-ends, machines); public clients rely on PKCE.</summary>
    public bool IsConfidential => Kind is ApplicationKindDomain.Web or ApplicationKindDomain.Machine;

    /// <summary>Interactive clients are OpenID Connect relying parties; machine clients are plain OAuth 2.0 clients.</summary>
    public AppProtocolDomain Protocol => Kind == ApplicationKindDomain.Machine ? AppProtocolDomain.OAuth : AppProtocolDomain.Oidc;
}
