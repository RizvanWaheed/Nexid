using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Tenant.Application.Features.Internal.Tenants;

/// <summary>GET <c>/internal/tenants/{ancestorId:guid}/descendants/{descendantId:guid}</c>: Is a tenant a descendant.</summary>
public sealed record IsDescendantQueryTenants(Guid AncestorId, Guid DescendantId) : IQueryCqrs<BoolDtoContracts>;
