using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Groups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Groups;

/// <summary>POST <c>/internal/groups/existing</c>: Filter existing group ids.</summary>
/// <remarks>Returns the subset of the given ids that exist in the current tenant (used to validate group-based MFA policies).</remarks>
public sealed class FilterExistingGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/groups");
        group.MapPost("/existing", (GroupIdsRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new FilterExistingQueryGroups(request), ct));
    }
}
