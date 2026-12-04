using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.AppOAuth;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/oauth</c>: Update OAuth of app.</summary>
public sealed class UpdateAppOAuth : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/oauth");
        group.MapPut("/", (Guid appId, OAuthSettingsInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandAppOAuth(appId, input), ct).ToHttpResultAsync());
    }
}
