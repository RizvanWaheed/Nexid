using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>Handles <see cref="GetByIdQueryUsers"/> (GET <c>/internal/users/{id:guid}</c>: Get user).</summary>
public sealed class GetByIdQueryHandlerUsers([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<GetByIdQueryUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetByIdQueryUsers query, CancellationToken ct)
    {
        var id = query.Id;
        return await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct) is { } u ? OutcomeCqrs.Ok(u.ToDto()) : OutcomeCqrs.NotFound();
    }
}
