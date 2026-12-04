using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Internal.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Internal.Reports;

/// <summary>GET <c>/internal/reports/mfa-users</c>: List MFA users.</summary>
public sealed class GetMfaUsersReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/reports/mfa-users", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetMfaUsersQueryReports(), ct));
    }
}
