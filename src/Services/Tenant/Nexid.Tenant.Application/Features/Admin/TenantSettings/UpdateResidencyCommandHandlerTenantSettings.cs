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

/// <summary>Handles <see cref="UpdateResidencyCommandTenantSettings"/> (PUT <c>/api/admin/tenant/residency</c>: Restrict transfers of personal data out of the region.)</summary>
public sealed class UpdateResidencyCommandHandlerTenantSettings(MutationContextCommon m) : ICommandHandlerCqrs<UpdateResidencyCommandTenantSettings, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateResidencyCommandTenantSettings command, CancellationToken ct)
    {
        var hosts = (command.Input.AllowedTransferHosts ?? []).Select(h => DomainNameServices.Normalize(h)).ToList();
        if (hosts.Any(h => h is null)) throw new DomainValidationExceptionDomain("Allowed hosts are host names such as siem.example.eu.");
        return await m.ApplyAsync("admin.tenant.residency_updated", t =>
        {
            var current = t.Residency;
            // The region is fixed when the organisation is created; only the transfer rules change here.
            t.DataResidency = new DataResidencyPolicyDomain { Region = current.Region, RestrictTransfers = command.Input.RestrictTransfers, AllowedTransferHosts = [.. hosts.Distinct()!] };
        }, ct);
    }
}
