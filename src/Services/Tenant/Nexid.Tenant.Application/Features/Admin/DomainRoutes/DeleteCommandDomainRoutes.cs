using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.DomainRoutes;

/// <summary>DELETE <c>/api/admin/tenant/domains/{id:guid}</c>: Stop routing a domain.</summary>
public sealed record DeleteCommandDomainRoutes(Guid Id) : ICommandCqrs<OutcomeCqrs>;
