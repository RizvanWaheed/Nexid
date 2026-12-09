using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Admin.Consents;

namespace Nexid.Privacy.Api.Endpoints.Admin.Consents;

/// <summary>GET <c>/api/admin/privacy/consents/summary</c>: How many users granted or withdrew each purpose.</summary>
public sealed class SummaryConsents : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/consents");
        group.MapGet("/summary", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new SummaryQueryConsents(), ct));
    }
}
