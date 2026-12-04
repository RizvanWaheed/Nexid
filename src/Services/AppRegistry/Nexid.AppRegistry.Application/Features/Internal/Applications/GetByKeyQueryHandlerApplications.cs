using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Services;
using Nexid.AppRegistry.Domain;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>Handles <see cref="GetByKeyQueryApplications"/> (GET <c>/internal/applications/by-key/{protocol}/{key}</c>: Get by key).</summary>
public sealed class GetByKeyQueryHandlerApplications([FromKeyedServices(DataSourcesCqrs.Read)] IAppRegistryDbContextAbstractions db) : IQueryHandlerCqrs<GetByKeyQueryApplications, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetByKeyQueryApplications query, CancellationToken ct)
    {
        var protocol = query.Protocol;
        var key = query.Key;
        return await (ProtocolKeyScope.IsGlobal(protocol) ? db.Apps.IgnoreQueryFilters() : db.Apps).AsNoTracking()
                .FirstOrDefaultAsync(a => a.Protocol == protocol && a.ProtocolKey == key, ct) is { } a
                ? OutcomeCqrs.Ok(a.ToInfo())
                : OutcomeCqrs.NotFound();
    }
}
