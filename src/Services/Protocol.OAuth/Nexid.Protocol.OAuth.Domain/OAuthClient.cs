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

    /// <summary>API resources (canonical identifiers, RFC 8707) this client may request tokens for. Empty: none.</summary>
    public List<string> Resources { get; set; } = [];

    /// <summary>RFC 8693: the client may exchange tokens issued for the APIs it serves (confidential clients only).</summary>
    public bool TokenExchange { get; set; }

    /// <summary><see cref="TokenExchangePolicy.Delegation"/> (default: the caller is recorded in <c>act</c>) or <see cref="TokenExchangePolicy.Impersonation"/>.</summary>
    public string TokenExchangeMode { get; set; } = TokenExchangePolicy.Delegation;

    /// <summary>
    /// API resources this client is the service behind: access tokens issued for them are the subject tokens it may
    /// exchange (an MCP server exchanging its caller's token to call the next API).
    /// </summary>
    public List<string> ServedResources { get; set; } = [];

    /// <summary>
    /// Who created the client: <see cref="SelfRegistrationRules.SourceAdmin"/>, <see cref="SelfRegistrationRules.SourceDynamic"/>
    /// (RFC 7591) or <see cref="SelfRegistrationRules.SourceMetadataDocument"/> (client ID metadata document).
    /// </summary>
    public string Source { get; set; } = SelfRegistrationRules.SourceAdmin;

    /// <summary>RFC 7592: hash of the registration access token the client uses to read, update or delete itself.</summary>
    public string? RegistrationTokenHash { get; set; }

    /// <summary>The metadata it registered with (or its metadata document), as JSON, for RFC 7592 reads.</summary>
    public string? Metadata { get; set; }

    /// <summary>When the metadata document was last fetched (CIMD clients).</summary>
    public DateTimeOffset? MetadataFetchedAt { get; set; }

    /// <summary>Last token issued to it; self-registered clients unused for long are deleted.</summary>
    public DateTimeOffset? LastUsedAt { get; set; }

    /// <summary>CIBA: the client may ask users for approval out of band (confidential clients only).</summary>
    public bool Ciba { get; set; }

    /// <summary>CIBA token delivery: <see cref="CibaRules.ModePoll"/> or <see cref="CibaRules.ModePing"/>.</summary>
    public string CibaDeliveryMode { get; set; } = CibaRules.ModePoll;

    /// <summary>CIBA ping mode: where Nexid posts the <c>auth_req_id</c> once the user has answered.</summary>
    public string? CibaNotificationEndpoint { get; set; }

    /// <summary>CIBA: requests must carry the user's own <c>user_code</c>.</summary>
    public bool CibaUserCode { get; set; }

    /// <summary>Confidential clients authenticate with a secret (web back-ends, machines); public clients rely on PKCE.</summary>
    public bool IsConfidential => Kind is ApplicationKindDomain.Web or ApplicationKindDomain.Machine;

    /// <summary>Interactive clients are OpenID Connect relying parties; machine clients are plain OAuth 2.0 clients.</summary>
    public AppProtocolDomain Protocol => Kind == ApplicationKindDomain.Machine ? AppProtocolDomain.OAuth : AppProtocolDomain.Oidc;
}
