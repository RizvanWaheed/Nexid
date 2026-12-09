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

namespace Nexid.Tenant.Application.Features.Admin.DomainRoutes;

/// <summary>Handles <see cref="VerifyCommandDomainRoutes"/> (POST <c>/api/admin/tenant/domains/{id:guid}/verify</c>: Check the DNS TXT record that proves ownership of the domain.)</summary>
public sealed class VerifyCommandHandlerDomainRoutes(DomainRouteService routes) : ICommandHandlerCqrs<VerifyCommandDomainRoutes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(VerifyCommandDomainRoutes command, CancellationToken ct)
    {
        return OutcomeCqrs.Ok(routes.View(await routes.VerifyAsync(command.Id, ct)));
    }
}
