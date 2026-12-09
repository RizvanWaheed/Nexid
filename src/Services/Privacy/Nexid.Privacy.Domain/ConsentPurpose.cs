using Nexid.Common.SharedKernel;

namespace Nexid.Privacy.Domain;

/// <summary>
/// A purpose the organisation processes personal data for (newsletter, analytics, sharing with partners…). A change that
/// needs fresh consent raises <see cref="Version"/>: earlier answers no longer count and users are asked again.
/// </summary>
public sealed class ConsentPurpose : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    /// <summary>Stable identifier for applications and exports, e.g. <c>marketing.email</c>.</summary>
    public required string Key { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public ConsentLegalBasis LegalBasis { get; set; }
    public int Version { get; set; } = 1;
    /// <summary>Ask users who have not answered the current version right after they sign in.</summary>
    public bool AskAtSignIn { get; set; }
    public bool Active { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
