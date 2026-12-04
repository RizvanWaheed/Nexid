using Nexid.Common.Cqrs;

namespace Nexid.Tenant.Application.Features.Internal.Tenants;

/// <summary>GET <c>/internal/tenants/{id:guid}</c>: Get tenant.</summary>
public sealed record GetByIdQueryTenants(Guid Id) : IQueryCqrs<OutcomeCqrs>;
