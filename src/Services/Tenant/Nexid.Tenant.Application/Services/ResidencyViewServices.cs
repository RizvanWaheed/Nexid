using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Services;

public static class ResidencyViewServices
{
    public static ResidencyViewContracts Of(DataResidencyPolicyDomain policy, ResidencyOptions installation)
    {
        var regions = installation.Regions.Select(r => new RegionViewContracts(r.Key, string.IsNullOrWhiteSpace(r.Value.Name) ? r.Key : r.Value.Name,
                string.IsNullOrWhiteSpace(r.Value.PublicOrigin) ? null : r.Value.PublicOrigin.TrimEnd('/'),
                string.Equals(r.Key, installation.Region, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        if (installation.Enabled && !regions.Any(r => r.Current))
            regions.Insert(0, new RegionViewContracts(installation.Region!, installation.Region!, null, true));
        return new ResidencyViewContracts(policy, installation.Enabled ? installation.Region : null, regions.OrderByDescending(r => r.Current).ThenBy(r => r.Name).ToList(),
            installation.ProcessorsInRegion);
    }
}
