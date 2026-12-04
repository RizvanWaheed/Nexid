using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>Handles <see cref="CountActiveQueryUsers"/> (GET <c>/internal/users/count-active</c>: Get count active).</summary>
public sealed class CountActiveQueryHandlerUsers([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<CountActiveQueryUsers, CountDtoContracts>
{
    public async Task<CountDtoContracts> HandleAsync(CountActiveQueryUsers query, CancellationToken ct)
    {
        var tenantId = query.TenantId;
        return new CountDtoContracts(tenantId is Guid tid
                ? await db.Users.IgnoreQueryFilters().CountAsync(u => u.TenantId == tid && u.Status == UserStatusDomain.Active, ct)
                : await db.Users.CountAsync(u => u.Status == UserStatusDomain.Active, ct));
    }
}
