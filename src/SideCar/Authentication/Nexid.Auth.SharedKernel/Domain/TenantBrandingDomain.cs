using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("TenantBranding")]
public sealed class TenantBrandingDomain
{
    public string? DisplayName { get; set; }
    public string? LogoUrl { get; set; }
    public string? FaviconUrl { get; set; }
    public string PrimaryColor { get; set; } = "#4F46E5";
    public string AccentColor { get; set; } = "#06B6D4";
    public string BackgroundColor { get; set; } = "#0B1020";
    public string SurfaceColor { get; set; } = "#FFFFFF";
    public string TextColor { get; set; } = "#0F172A";
    public string? LoginTitle { get; set; }
    public string? LoginSubtitle { get; set; }
    public string? PrivacyPolicyUrl { get; set; }
    public string? TermsUrl { get; set; }
    public string? SupportEmail { get; set; }
}
