using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Features.Admin.Webhooks;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.Webhooks;

/// <summary>POST <c>/api/admin/webhooks/{id:guid}/test</c>: Send a test event.</summary>
/// <remarks>Appends a synthetic event synchronously and routes it to this subscription only.</remarks>
public sealed class TestWebhooks : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/webhooks");
        group.MapPost("/{id:guid}/test", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new TestCommandWebhooks(id), ct).ToHttpResultAsync());
    }
}
