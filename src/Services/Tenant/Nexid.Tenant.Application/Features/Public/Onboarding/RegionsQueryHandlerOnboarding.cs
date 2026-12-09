using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Public.Onboarding;

/// <summary>Handles <see cref="RegionsQueryOnboarding"/> (GET <c>/api/onboarding/regions</c>: Regions a new organisation can be created in (data residency).)</summary>
public sealed class RegionsQueryHandlerOnboarding(IOptions<NexidOptions> options) : IQueryHandlerCqrs<RegionsQueryOnboarding, IReadOnlyList<RegionViewContracts>>
{
    public async Task<IReadOnlyList<RegionViewContracts>> HandleAsync(RegionsQueryOnboarding query, CancellationToken ct)
    {
        await Task.CompletedTask;
        return ResidencyViewServices.Of(new DataResidencyPolicyDomain(), options.Value.Residency).Regions;
    }
}
