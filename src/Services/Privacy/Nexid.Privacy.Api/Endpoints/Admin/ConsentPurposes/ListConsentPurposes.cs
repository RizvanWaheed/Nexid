using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

namespace Nexid.Privacy.Api.Endpoints.Admin.ConsentPurposes;

/// <summary>GET <c>/api/admin/privacy/purposes</c>: Processing purposes.</summary>
public sealed class ListConsentPurposes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/purposes");
        group.MapGet("/", (bool? includeRetired, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryConsentPurposes(includeRetired), ct));
    }
}
