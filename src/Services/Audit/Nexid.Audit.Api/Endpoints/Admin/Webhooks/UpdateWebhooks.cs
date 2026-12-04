using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Contracts;
using Nexid.Audit.Application.Features.Admin.Webhooks;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.Webhooks;

/// <summary>PUT <c>/api/admin/webhooks/{id:guid}</c>: Update webhook.</summary>
public sealed class UpdateWebhooks : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/webhooks");
        group.MapPut("/{id:guid}", (Guid id, WebhookInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandWebhooks(id, input), ct).ToHttpResultAsync());
    }
}
