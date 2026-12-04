using Nexid.Common.Cqrs;
using Nexid.Protocol.Radius.Application.Contracts;
using Nexid.Protocol.Radius.Application.Services;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>Handles <see cref="GetQueryAppRadius"/> (GET <c>/api/admin/apps/{appId:guid}/radius</c>: Get RADIUS settings).</summary>
public sealed class GetQueryHandlerAppRadius(RadiusClientAdminService svc) : IQueryHandlerCqrs<GetQueryAppRadius, RadiusServerInfoContracts>
{
    public Task<RadiusServerInfoContracts> HandleAsync(GetQueryAppRadius query, CancellationToken ct)
    {
        var appId = query.AppId;
        return svc.GetAsync(appId, ct);
    }
}
