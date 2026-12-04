using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Features.Admin.AppWsFederation;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.WsFederation.Api.Endpoints.Admin.AppWsFederation;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/wsfed</c>: Update WS-Fed of app.</summary>
public sealed class UpdateAppWsFederation : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/wsfed");
        group.MapPut("/", (Guid appId, RelyingPartyInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandAppWsFederation(appId, input), ct));
    }
}
