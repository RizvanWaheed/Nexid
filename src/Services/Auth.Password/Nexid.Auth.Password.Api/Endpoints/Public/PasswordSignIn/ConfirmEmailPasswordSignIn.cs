using Nexid.Auth.Password.Application.Contracts;
using Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/confirm-email</c>: Confirm e-mail address.</summary>
public sealed class ConfirmEmailPasswordSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/password");
        group.MapPost("/confirm-email", (ConfirmEmailRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ConfirmEmailCommandPasswordSignIn(req), ct).ToHttpResultAsync());
    }
}
