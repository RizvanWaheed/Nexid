using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Internal.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Internal.Reports;

/// <summary>GET <c>/internal/reports/factor-users</c>: List factor users.</summary>
public sealed class GetFactorUsersReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/reports");
        group.MapGet("/factor-users", (string method, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetFactorUsersQueryReports(method), ct));
    }
}
