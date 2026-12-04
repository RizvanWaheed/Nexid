using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Application.Features.Internal.Reports;

/// <summary>Handles <see cref="GetApplicationsMfaQueryReports"/> (GET <c>/internal/reports/applications-mfa</c>: Get applications MFA).</summary>
public sealed class GetApplicationsMfaQueryHandlerReports([FromKeyedServices(DataSourcesCqrs.Read)] IAppRegistryDbContextAbstractions db) : IQueryHandlerCqrs<GetApplicationsMfaQueryReports, CountDtoContracts>
{
    public async Task<CountDtoContracts> HandleAsync(GetApplicationsMfaQueryReports query, CancellationToken ct)
    {
        return new CountDtoContracts(await db.Apps.CountAsync(a => a.MfaPolicy != MfaPolicyModeDomain.Optional, ct));
    }
}
