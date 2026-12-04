using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.WsFederation.Domain;

/// <summary>A WS-Federation passive relying party (one per App Registry application with protocol WsFederation).</summary>
public sealed class WsFedRelyingParty : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ApplicationId { get; set; }
    /// <summary>wtrealm — the RP identifier and token audience.</summary>
    public required string Realm { get; set; }
    /// <summary>Registered wreply URLs; tokens are only posted to these.</summary>
    public List<string> ReplyUrls { get; set; } = [];
    public WsFedTokenType TokenType { get; set; } = WsFedTokenType.Saml11;
    /// <summary>Claim used as the NameIdentifier (email, preferred_username or sub).</summary>
    public string NameIdClaim { get; set; } = "email";
    public int TokenLifetimeMinutes { get; set; } = 60;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>The wreply to post to: the requested one if registered, else the first registered URL.</summary>
    public string? ResolveReply(string? requested) =>
        string.IsNullOrEmpty(requested) ? ReplyUrls.FirstOrDefault() : ReplyUrls.FirstOrDefault(u => string.Equals(u, requested, StringComparison.Ordinal));

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Realm) || Realm.Length > 1024) throw new DomainValidationExceptionDomain("Realm is required (max 1024 characters).");
        if (ReplyUrls.Count == 0) throw new DomainValidationExceptionDomain("At least one reply URL is required.");
        foreach (var url in ReplyUrls)
            if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || !(u.Scheme == "https" || u.Scheme == "http" && u.IsLoopback))
                throw new DomainValidationExceptionDomain($"Reply URL '{url}' must be an absolute HTTPS URL.");
        if (NameIdClaim is not ("email" or "preferred_username" or "sub")) throw new DomainValidationExceptionDomain("NameIdentifier claim must be email, preferred_username or sub.");
        if (TokenLifetimeMinutes is < 5 or > 600) throw new DomainValidationExceptionDomain("Token lifetime must be 5–600 minutes.");
    }
}
