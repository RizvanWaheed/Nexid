using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Internal.Tenants;

/// <summary>Handles <see cref="IsDescendantQueryTenants"/> (GET <c>/internal/tenants/{ancestorId:guid}/descendants/{descendantId:guid}</c>: Is a tenant a descendant).</summary>
public sealed class IsDescendantQueryHandlerTenants(LocalTenantDirectoryServices tenants) : IQueryHandlerCqrs<IsDescendantQueryTenants, BoolDtoContracts>
{
    public async Task<BoolDtoContracts> HandleAsync(IsDescendantQueryTenants query, CancellationToken ct)
    {
        var ancestorId = query.AncestorId;
        var descendantId = query.DescendantId;
        return new BoolDtoContracts(await tenants.IsSelfOrDescendantAsync(ancestorId, descendantId, ct));
    }
}
