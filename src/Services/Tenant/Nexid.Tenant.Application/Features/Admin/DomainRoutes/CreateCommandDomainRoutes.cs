using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.DomainRoutes;

/// <summary>POST <c>/api/admin/tenant/domains</c>: Route an e-mail domain to an identity provider.</summary>
public sealed record CreateCommandDomainRoutes(DomainRouteInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
