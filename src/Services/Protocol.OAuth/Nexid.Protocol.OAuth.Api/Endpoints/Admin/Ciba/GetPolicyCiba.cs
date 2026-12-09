using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.Ciba;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.Ciba;

/// <summary>GET <c>/api/admin/oauth/ciba</c>: Backchannel authentication (CIBA) rules of the organisation.</summary>
public sealed class GetPolicyCiba : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/oauth/ciba");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetPolicyQueryCiba(), ct));
    }
}
