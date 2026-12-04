using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Reports;

/// <summary>Handles <see cref="GetApplicationsQueryReports"/> (GET <c>/internal/reports/applications</c>: Applications report data).</summary>
public sealed class GetApplicationsQueryHandlerReports([FromKeyedServices(DataSourcesCqrs.Read)] IAppRegistryDbContextAbstractions db) : IQueryHandlerCqrs<GetApplicationsQueryReports, CountDtoContracts>
{
    public async Task<CountDtoContracts> HandleAsync(GetApplicationsQueryReports query, CancellationToken ct)
    {
        return new CountDtoContracts(await db.Apps.CountAsync(ct));
    }
}
