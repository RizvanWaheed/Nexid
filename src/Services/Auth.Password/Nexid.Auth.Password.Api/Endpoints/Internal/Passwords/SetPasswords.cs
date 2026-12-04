using Nexid.Auth.Password.Application.Features.Internal.Passwords;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Internal.Passwords;

/// <summary>POST <c>/internal/passwords/{userId:guid}</c>: Set initial password.</summary>
public sealed class SetPasswords : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/passwords/{userId:guid}", (Guid userId, SetPasswordRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SetCommandPasswords(userId, req), ct).ToHttpResultAsync());
    }
}
