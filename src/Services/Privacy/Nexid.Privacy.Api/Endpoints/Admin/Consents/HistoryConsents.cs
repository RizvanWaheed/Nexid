using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Admin.Consents;

namespace Nexid.Privacy.Api.Endpoints.Admin.Consents;

/// <summary>GET <c>/api/admin/privacy/consents</c>: A user's consent history.</summary>
public sealed class HistoryConsents : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/consents");
        group.MapGet("/", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new HistoryQueryConsents(userId), ct));
    }
}
