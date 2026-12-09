using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.Ciba;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.Ciba;

/// <summary>PUT <c>/api/admin/oauth/ciba</c>: Update the backchannel authentication (CIBA) rules.</summary>
public sealed class UpdatePolicyCiba : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/oauth/ciba");
        group.MapPut("/", (CibaPolicyInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdatePolicyCommandCiba(input), ct).ToHttpResultAsync());
    }
}
