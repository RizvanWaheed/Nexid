namespace Nexid.Auth;

/// <summary>
/// Data residency of an installation (<c>Nexid:Residency</c>). Each region runs its own installation with its own
/// databases; <see cref="Region"/> names this one. Organisations created here belong to it, and every service refuses to
/// serve an organisation of another region (HTTP 421 with the region's address from <see cref="Regions"/>).
/// </summary>
public sealed class ResidencyOptions
{
    /// <summary>Region code of this installation, e.g. <c>eu</c>, <c>us</c>, <c>pk</c>. Empty: residency is off.</summary>
    public string? Region { get; set; }

    /// <summary>Every region an organisation can be created in (this one included): code → name and public origin.</summary>
    public Dictionary<string, ResidencyRegionOptions> Regions { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// External processors located in this region: <c>email</c> (the SMTP relay), <c>sms</c>, <c>push</c>. Organisations
    /// that restrict transfers do not send personal data to a processor missing here.
    /// </summary>
    public List<string> ProcessorsInRegion { get; set; } = [];

    public bool Enabled => !string.IsNullOrWhiteSpace(Region);

    public bool ProcessorInRegion(string processor) =>
        ProcessorsInRegion.Any(p => string.Equals(p.Trim(), processor, StringComparison.OrdinalIgnoreCase));

    /// <summary>Public origin of the installation serving <paramref name="region"/>, when configured.</summary>
    public string? OriginOf(string? region) =>
        region is not null && Regions.TryGetValue(region, out var r) && !string.IsNullOrWhiteSpace(r.PublicOrigin) ? r.PublicOrigin.TrimEnd('/') : null;
}

public sealed class ResidencyRegionOptions
{
    public string Name { get; set; } = string.Empty;
    public string PublicOrigin { get; set; } = string.Empty;
}
