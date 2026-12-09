using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.DomainRoutes;

/// <summary>PUT <c>/api/admin/tenant/domains/{id:guid}</c>: Change the identity provider or options of a domain route.</summary>
public sealed record UpdateCommandDomainRoutes(Guid Id, DomainRouteInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
