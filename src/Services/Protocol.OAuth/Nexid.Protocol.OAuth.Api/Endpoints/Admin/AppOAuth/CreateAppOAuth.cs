using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.AppOAuth;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/oauth</c>: Configure the OAuth/OIDC client.</summary>
public sealed class CreateAppOAuth : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/oauth");
        group.MapPost("/", (Guid appId, CreateOAuthClientInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandAppOAuth(appId, input), ct).ToHttpResultAsync());
    }
}
