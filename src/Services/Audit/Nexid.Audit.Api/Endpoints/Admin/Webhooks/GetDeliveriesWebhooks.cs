using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Features.Admin.Webhooks;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.Webhooks;

/// <summary>GET <c>/api/admin/webhooks/{id:guid}/deliveries</c>: List deliveries of webhook.</summary>
public sealed class GetDeliveriesWebhooks : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/webhooks");
        group.MapGet("/{id:guid}/deliveries", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetDeliveriesQueryWebhooks(id), ct));
    }
}
