using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Privacy.Application.Features.Admin.PrivacyRequests;
using Nexid.Common.Hosting;

namespace Nexid.Privacy.Api.Endpoints.Admin.PrivacyRequests;

/// <summary>GET <c>/api/admin/privacy/requests/{id:guid}</c>: Get privacy request.</summary>
public sealed class GetByIdPrivacyRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/requests");
        group.MapGet("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetByIdQueryPrivacyRequests(id), ct));
    }
}
