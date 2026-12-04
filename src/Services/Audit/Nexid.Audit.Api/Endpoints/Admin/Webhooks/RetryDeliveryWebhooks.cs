using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Features.Admin.Webhooks;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.Webhooks;

/// <summary>POST <c>/api/admin/webhooks/deliveries/{deliveryId:guid}/retry</c>: Retry a webhook delivery.</summary>
public sealed class RetryDeliveryWebhooks : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/webhooks");
        group.MapPost("/deliveries/{deliveryId:guid}/retry", (Guid deliveryId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RetryDeliveryCommandWebhooks(deliveryId), ct).ToHttpResultAsync());
    }
}
