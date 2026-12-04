using Nexid.Auth.Password.Application.Contracts;
using Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/register</c>: Self-register an account.</summary>
public sealed class RegisterPasswordSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/password");
        group.MapPost("/register", (RegisterRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RegisterCommandPasswordSignIn(req), ct).ToHttpResultAsync());
    }
}
