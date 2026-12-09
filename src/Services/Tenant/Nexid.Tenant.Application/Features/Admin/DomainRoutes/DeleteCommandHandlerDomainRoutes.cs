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

/// <summary>Handles <see cref="DeleteCommandDomainRoutes"/> (DELETE <c>/api/admin/tenant/domains/{id:guid}</c>: Stop routing a domain.)</summary>
public sealed class DeleteCommandHandlerDomainRoutes(DomainRouteService routes) : ICommandHandlerCqrs<DeleteCommandDomainRoutes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandDomainRoutes command, CancellationToken ct)
    {
        await routes.DeleteAsync(command.Id, ct);
        return OutcomeCqrs.NoContent();
    }
}
