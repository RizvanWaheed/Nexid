using Nexid.Auth.Password.Application.Contracts;
using Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/forgot</c>: Request a password reset e-mail.</summary>
public sealed class ForgotPasswordSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/password");
        group.MapPost("/forgot", (ForgotPasswordRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ForgotCommandPasswordSignIn(req), ct).ToHttpResultAsync());
    }
}
