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

/// <summary>Handles <see cref="UpdateCommandDomainRoutes"/> (PUT <c>/api/admin/tenant/domains/{id:guid}</c>: Change the identity provider or options of a domain route.)</summary>
public sealed class UpdateCommandHandlerDomainRoutes(DomainRouteService routes) : ICommandHandlerCqrs<UpdateCommandDomainRoutes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandDomainRoutes command, CancellationToken ct)
    {
        return OutcomeCqrs.Ok(routes.View(await routes.UpdateAsync(command.Id, command.Input, ct)));
    }
}
