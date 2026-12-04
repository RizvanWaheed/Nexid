using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Contracts;
using Nexid.Audit.Application.Features.Admin.Webhooks;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.Webhooks;

/// <summary>POST <c>/api/admin/webhooks</c>: Create webhook.</summary>
public sealed class CreateWebhooks : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/webhooks");
        group.MapPost("/", (WebhookInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandWebhooks(input), ct).ToHttpResultAsync());
    }
}
