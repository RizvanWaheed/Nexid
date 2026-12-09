namespace Nexid.Auth;

/// <summary>Platform-wide settings shared by every service (section "Nexid").</summary>
public sealed class NexidOptions
{
    public const string Section = "Nexid";

    /// <summary>Externally visible origin of the gateway, e.g. https://id.example.com.</summary>
    public string PublicOrigin { get; set; } = "https://localhost:8443";
    public string ProductName { get; set; } = "Nexid";
    /// <summary>Optional parent domain for subdomain tenant routing.</summary>
    public string? BaseDomain { get; set; }
    public bool AllowPublicSignup { get; set; } = true;
    public bool HibpFailClosed { get; set; }
    public bool AllowInsecureWebhooks { get; set; }
    public string SessionCookieName { get; set; } = "nexid_session";
    /// <summary>Data residency of this installation (section <c>Nexid:Residency</c>); off while <c>Region</c> is empty.</summary>
    public ResidencyOptions Residency { get; set; } = new();

    public Uri PublicOriginUri => new(PublicOrigin.TrimEnd('/') + "/");
}
