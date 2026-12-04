using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.DirectoryViews;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.DirectoryViews;

/// <summary>GET <c>/internal/directory-view</c>: Get directory view.</summary>
public sealed class GetDirectoryViews : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/directory-view");
        group.MapGet("/", (Guid applicationId, bool? assignedOnly, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryDirectoryViews(applicationId, assignedOnly), ct));
    }
}
