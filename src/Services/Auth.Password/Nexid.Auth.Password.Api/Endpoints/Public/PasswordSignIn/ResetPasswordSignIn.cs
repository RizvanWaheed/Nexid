using Nexid.Auth.Password.Application.Contracts;
using Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/reset</c>: Reset password with a token.</summary>
public sealed class ResetPasswordSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/password");
        group.MapPost("/reset", (ResetPasswordRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ResetCommandPasswordSignIn(req), ct).ToHttpResultAsync());
    }
}
