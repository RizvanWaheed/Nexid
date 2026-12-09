using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>
/// An organisation's rules for clients that register themselves (RFC 7591) or are identified by a client metadata
/// document (CIMD). One row per organisation; none means <see cref="ModeToken"/> without metadata documents.
/// </summary>
public sealed class RegistrationPolicy : ITenantOwnedDomain
{
    public const string ModeOff = "off";
    public const string ModeToken = "token";
    public const string ModeOpen = "open";

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }

    /// <summary><see cref="ModeOff"/>, <see cref="ModeToken"/> (an initial access token is required) or <see cref="ModeOpen"/> (anonymous MCP clients).</summary>
    public string Mode { get; set; } = ModeToken;

    /// <summary>Accept clients whose client_id is an https URL serving their metadata (OAuth Client ID Metadata Document).</summary>
    public bool ClientMetadataDocuments { get; set; }

    /// <summary>Hosts (and their subdomains) whose metadata documents are trusted; empty: any host.</summary>
    public List<string> TrustedClientDomains { get; set; } = [];

    /// <summary>Self-registered clients unused for this many days are deleted (1–3650).</summary>
    public int UnusedClientDays { get; set; } = 30;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public static bool IsMode(string? mode) => mode is ModeOff or ModeToken or ModeOpen;
}
