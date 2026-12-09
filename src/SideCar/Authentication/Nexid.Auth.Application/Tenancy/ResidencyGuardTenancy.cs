namespace Nexid.Auth.Tenancy;

/// <summary>Data-residency rules shared by the request pipeline and the services that send data out.</summary>
public static class ResidencyGuardTenancy
{
    /// <summary>
    /// True when this installation has a region and the organisation belongs to a different one. Organisations without a
    /// region (created before residency was configured) are served.
    /// </summary>
    public static bool Misplaced(ResidencyOptions installation, string? tenantRegion) =>
        installation.Enabled && !string.IsNullOrWhiteSpace(tenantRegion)
        && !string.Equals(installation.Region, tenantRegion, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// May personal data of <paramref name="tenant"/> go to the external <paramref name="processor"/> (email, sms, push)?
    /// Only organisations that restrict transfers are limited: the processor must be declared in this region.
    /// </summary>
    public static bool MayUseProcessor(ResidencyOptions installation, TenantInfoTenancy tenant, string processor) =>
        !tenant.DataResidency.RestrictTransfers || installation.ProcessorInRegion(processor);
}
