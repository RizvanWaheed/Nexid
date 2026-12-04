using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Features.Internal.LoginOptions;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Internal.LoginOptions;

/// <summary>GET <c>/internal/login-options</c>: List login options.</summary>
/// <remarks>Login page buttons (Tenant service auth context).</remarks>
public sealed class GetLoginOptions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/login-options", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryLoginOptions(), ct));
    }
}
