using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>Handles <see cref="GetByIdQueryApplications"/> (GET <c>/internal/applications/{id:guid}</c>: Get application).</summary>
public sealed class GetByIdQueryHandlerApplications([FromKeyedServices(DataSourcesCqrs.Read)] IAppRegistryDbContextAbstractions db) : IQueryHandlerCqrs<GetByIdQueryApplications, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetByIdQueryApplications query, CancellationToken ct)
    {
        var id = query.Id;
        return await db.Apps.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct) is { } a ? OutcomeCqrs.Ok(a.ToInfo()) : OutcomeCqrs.NotFound();
    }
}
