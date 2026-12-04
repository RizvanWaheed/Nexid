using Nexid.Auth.Password.Application.Contracts;
using Nexid.Auth.Password.Application.Features.Account.Passwords;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Account.Passwords;

/// <summary>POST <c>/api/account/password</c>: Change my password.</summary>
public sealed class ChangePasswords : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/password");
        group.MapPost("/", (ChangePasswordRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ChangeCommandPasswords(req), ct).ToHttpResultAsync());
    }
}
