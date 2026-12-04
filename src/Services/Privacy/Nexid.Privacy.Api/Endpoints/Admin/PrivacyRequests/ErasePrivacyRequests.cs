using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Privacy.Application.Features.Admin.PrivacyRequests;
using Nexid.Common.Hosting;

namespace Nexid.Privacy.Api.Endpoints.Admin.PrivacyRequests;

/// <summary>POST <c>/api/admin/privacy/requests/{id:guid}/erase</c>: Erase the subject's personal data.</summary>
public sealed class ErasePrivacyRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/requests");
        group.MapPost("/{id:guid}/erase", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new EraseCommandPrivacyRequests(id), ct).ToHttpResultAsync());
    }
}
