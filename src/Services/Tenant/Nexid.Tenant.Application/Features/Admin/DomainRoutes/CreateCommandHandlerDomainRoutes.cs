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

/// <summary>Handles <see cref="CreateCommandDomainRoutes"/> (POST <c>/api/admin/tenant/domains</c>: Route an e-mail domain to an identity provider.)</summary>
public sealed class CreateCommandHandlerDomainRoutes(ITenantContextTenancy tc, DomainRouteService routes) : ICommandHandlerCqrs<CreateCommandDomainRoutes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandDomainRoutes command, CancellationToken ct)
    {
        var route = await routes.CreateAsync(tc.Require(), command.Input, ct);
        return OutcomeCqrs.Created($"/api/admin/tenant/domains/{route.Id}", routes.View(route));
    }
}
