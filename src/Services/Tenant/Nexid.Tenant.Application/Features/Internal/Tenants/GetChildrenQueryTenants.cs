using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Tenant.Application.Features.Internal.Tenants;

/// <summary>GET <c>/internal/tenants/{id:guid}/children</c>: List child tenants.</summary>
public sealed record GetChildrenQueryTenants(Guid Id) : IQueryCqrs<List<TenantChildDtoContracts>>;
