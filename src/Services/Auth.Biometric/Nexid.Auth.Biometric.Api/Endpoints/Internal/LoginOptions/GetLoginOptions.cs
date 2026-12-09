using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Biometric.Application.Features.Internal.LoginOptions;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Biometric.Api.Endpoints.Internal.LoginOptions;

/// <summary>GET <c>/internal/login-options</c>: biometric sign-in for the auth context.</summary>
public sealed class GetLoginOptions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/login-options", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetQueryLoginOptions(), ct));
    }
}
