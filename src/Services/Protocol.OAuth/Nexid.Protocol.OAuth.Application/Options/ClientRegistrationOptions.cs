namespace Nexid.Protocol.OAuth.Application.Options;

/// <summary>
/// <c>Nexid:OAuth:Registration</c>: OAuth 2.0 Dynamic Client Registration (RFC 7591/7592) and client ID metadata
/// documents for the whole installation. Each organisation then chooses its own mode in Admin → Client registration.
/// </summary>
public sealed class ClientRegistrationOptions
{
    public const string Section = "Nexid:OAuth:Registration";

    /// <summary>Off: no registration endpoint and no metadata documents, whatever the organisations chose.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Off: client ID metadata documents are refused everywhere (and not advertised).</summary>
    public bool ClientMetadataDocuments { get; set; } = true;

    /// <summary>
    /// The organisation (slug) self-registering clients belong to when the request names none (no <c>?tenant=</c>, no
    /// organisation hostname, no initial access token). Empty: such registrations are refused.
    /// </summary>
    public string? DefaultTenant { get; set; }

    /// <summary>Registrations per client IP address per hour (each replica counts its own).</summary>
    public int MaxRegistrationsPerHour { get; set; } = 20;

    /// <summary>Metadata documents: time allowed to fetch one, largest accepted, and how long a fetched one is reused.</summary>
    public TimeSpan MetadataDocumentTimeout { get; set; } = TimeSpan.FromSeconds(5);
    public int MetadataDocumentMaxBytes { get; set; } = 5 * 1024;
    public TimeSpan MetadataDocumentRefresh { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Development only: allow metadata documents on private or loopback addresses (refused otherwise, against SSRF).</summary>
    public bool AllowPrivateNetworks { get; set; }
}
