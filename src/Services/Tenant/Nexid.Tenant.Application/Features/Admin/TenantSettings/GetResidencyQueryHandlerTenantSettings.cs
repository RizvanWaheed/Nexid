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

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="GetResidencyQueryTenantSettings"/> (GET <c>/api/admin/tenant/residency</c>: The organisation's data region and transfer rules.)</summary>
public sealed class GetResidencyQueryHandlerTenantSettings(ITenantContextTenancy tc, IOptions<NexidOptions> options) : IQueryHandlerCqrs<GetResidencyQueryTenantSettings, ResidencyViewContracts>
{
    public async Task<ResidencyViewContracts> HandleAsync(GetResidencyQueryTenantSettings query, CancellationToken ct)
    {
        await Task.CompletedTask;
        return ResidencyViewServices.Of(tc.Require().DataResidency, options.Value.Residency);
    }
}
