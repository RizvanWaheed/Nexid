using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>Handles <see cref="GetReferenceQueryApplications"/> (GET <c>/internal/applications/reference</c>: Get the tenant reference application).</summary>
public sealed class GetReferenceQueryHandlerApplications([FromKeyedServices(DataSourcesCqrs.Read)] IAppRegistryDbContextAbstractions db) : IQueryHandlerCqrs<GetReferenceQueryApplications, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetReferenceQueryApplications query, CancellationToken ct)
    {
        return await db.Apps.AsNoTracking().FirstOrDefaultAsync(a => a.IsReferenceApp && a.ProtocolKey != null, ct) is { } a
                ? OutcomeCqrs.Ok(new ReferenceAppDtoContracts(a.Id, a.ProtocolKey!))
                : OutcomeCqrs.NotFound();
    }
}
