using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Contracts;

/// <param name="InstallationRegion">Region of this installation (null: residency is not configured).</param>
public sealed record ResidencyViewContracts(DataResidencyPolicyDomain Policy, string? InstallationRegion, IReadOnlyList<RegionViewContracts> Regions,
    IReadOnlyList<string> ProcessorsInRegion);
