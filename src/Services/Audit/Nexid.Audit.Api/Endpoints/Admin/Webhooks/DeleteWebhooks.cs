using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Features.Admin.Webhooks;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.Webhooks;

/// <summary>DELETE <c>/api/admin/webhooks/{id:guid}</c>: Delete webhook.</summary>
public sealed class DeleteWebhooks : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/webhooks");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandWebhooks(id), ct).ToHttpResultAsync());
    }
}
