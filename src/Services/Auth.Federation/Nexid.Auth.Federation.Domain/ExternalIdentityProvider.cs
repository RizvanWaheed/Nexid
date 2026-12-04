using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Federation.Domain;

/// <summary>Social login (Google/GitHub/Microsoft/Apple) or enterprise OIDC federation, configured without code.</summary>
public sealed class ExternalIdentityProvider : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public ExternalProviderKindDomain Kind { get; set; }
    public required string DisplayName { get; set; }
    public required string ClientId { get; set; }
    public string? ClientSecretProtected { get; set; }
    public string? Scopes { get; set; }
    /// <summary>OIDC issuer (generic OIDC) or Entra tenant ("common", "organizations", GUID) for Microsoft.</summary>
    public string? Authority { get; set; }
    public string? AppleTeamId { get; set; }
    public string? AppleKeyId { get; set; }
    public string? ApplePrivateKeyProtected { get; set; }
    public bool Enabled { get; set; } = true;
    public bool AutoProvision { get; set; } = true;
    public bool AutoLinkByVerifiedEmail { get; set; } = true;
    public Guid? DefaultGroupId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public bool IsFederation => Kind == ExternalProviderKindDomain.Oidc;
}
