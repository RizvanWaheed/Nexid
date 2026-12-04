using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Features.Admin.Webhooks;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.Webhooks;

/// <summary>POST <c>/api/admin/webhooks/{id:guid}/rotate-secret</c>: Rotate webhook signing secret.</summary>
public sealed class RotateSecretWebhooks : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/webhooks");
        group.MapPost("/{id:guid}/rotate-secret", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RotateSecretCommandWebhooks(id), ct));
    }
}
