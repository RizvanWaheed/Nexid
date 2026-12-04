using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Domain;

/// <summary>Identity record (profile, lifecycle, source). Credentials live in the authentication-method services.</summary>
public sealed class User : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string UserName { get; set; }
    public required string NormalizedUserName { get; set; }
    public string? Email { get; set; }
    public string? NormalizedEmail { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? PhoneNumber { get; set; }
    public string? DisplayName { get; set; }
    public string? GivenName { get; set; }
    public string? FamilyName { get; set; }
    public string? Department { get; set; }
    public string? JobTitle { get; set; }
    public string? Locale { get; set; }
    public Guid? ManagerId { get; set; }
    public UserStatusDomain Status { get; set; } = UserStatusDomain.Active;
    public IdentitySourceDomain Source { get; set; } = IdentitySourceDomain.Local;
    public Guid? SourceConnectorId { get; set; }
    public string? ExternalId { get; set; }
    public AdminRoleDomain AdminRole { get; set; } = AdminRoleDomain.None;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastLoginAt { get; set; }
    public DateTimeOffset? StatusChangedAt { get; set; }
    public DateTimeOffset? TermsAcceptedAt { get; set; }
    public string? PrivacyPolicyVersion { get; set; }
    /// <summary>Set after an LGPD erasure: PII removed, the row kept so audit references stay valid.</summary>
    public bool Pseudonymized { get; set; }

    public string ResolveDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(DisplayName)) return DisplayName;
        var composed = string.Join(' ', new[] { GivenName, FamilyName }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return composed.Length > 0 ? composed : UserName;
    }

    public static string Normalize(string value) => value.Trim().ToUpperInvariant();
}
