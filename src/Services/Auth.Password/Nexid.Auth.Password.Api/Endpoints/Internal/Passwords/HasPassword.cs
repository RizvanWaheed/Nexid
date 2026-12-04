using Nexid.Auth.Password.Application.Features.Internal.Passwords;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Internal.Passwords;

/// <summary>GET <c>/internal/passwords/{userId:guid}/exists</c>: Does the user have a password.</summary>
public sealed class HasPassword : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/passwords/{userId:guid}/exists", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new HasPasswordQueryPasswords(userId), ct));
    }
}
