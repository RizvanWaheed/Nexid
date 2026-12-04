using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Reports;

/// <summary>GET <c>/internal/reports/users</c>: Users report data.</summary>
public sealed class GetUsersReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/reports/users", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetUsersQueryReports(), ct));
    }
}
