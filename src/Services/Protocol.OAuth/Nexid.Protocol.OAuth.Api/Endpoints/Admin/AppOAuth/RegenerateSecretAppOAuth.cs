using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.AppOAuth;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/oauth/secret</c>: Regenerate the client secret.</summary>
public sealed class RegenerateSecretAppOAuth : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/oauth");
        group.MapPost("/secret", (Guid appId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RegenerateSecretCommandAppOAuth(appId), ct));
    }
}
