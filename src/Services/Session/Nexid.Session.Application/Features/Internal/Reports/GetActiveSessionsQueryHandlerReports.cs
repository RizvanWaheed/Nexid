using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Session.Application.Abstractions;

namespace Nexid.Session.Application.Features.Internal.Reports;

/// <summary>Handles <see cref="GetActiveSessionsQueryReports"/> (GET <c>/internal/reports/active-sessions</c>: List active sessions).</summary>
public sealed class GetActiveSessionsQueryHandlerReports([FromKeyedServices(DataSourcesCqrs.Read)] ISessionDbContextAbstractions db, TimeProvider time) : IQueryHandlerCqrs<GetActiveSessionsQueryReports, CountDtoContracts>
{
    public async Task<CountDtoContracts> HandleAsync(GetActiveSessionsQueryReports query, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return new CountDtoContracts(await db.Sessions.CountAsync(s => s.RevokedAt == null && s.ExpiresAt > now, ct));
    }
}
