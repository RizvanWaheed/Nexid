using Nexid.Auth.Password.Application.Contracts;
using Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/verify</c>: Sign in with password.</summary>
public sealed class SignInPasswordSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/password");
        group.MapPost("/verify", (VerifyPasswordRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SignInCommandPasswordSignIn(req), ct).ToHttpResultAsync());
    }
}
