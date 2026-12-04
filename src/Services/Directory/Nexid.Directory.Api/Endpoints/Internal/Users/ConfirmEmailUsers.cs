using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Users;

/// <summary>POST <c>/internal/users/{id:guid}/email-confirmed</c>: Mark e-mail as confirmed.</summary>
public sealed class ConfirmEmailUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/users");
        group.MapPost("/{id:guid}/email-confirmed", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ConfirmEmailCommandUsers(id), ct).ToHttpResultAsync());
    }
}
