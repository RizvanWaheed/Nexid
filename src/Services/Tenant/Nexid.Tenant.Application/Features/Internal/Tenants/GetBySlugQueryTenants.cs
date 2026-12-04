using Nexid.Common.Cqrs;

namespace Nexid.Tenant.Application.Features.Internal.Tenants;

/// <summary>GET <c>/internal/tenants/by-slug/{slug}</c>: Get by slug.</summary>
public sealed record GetBySlugQueryTenants(string Slug) : IQueryCqrs<OutcomeCqrs>;
