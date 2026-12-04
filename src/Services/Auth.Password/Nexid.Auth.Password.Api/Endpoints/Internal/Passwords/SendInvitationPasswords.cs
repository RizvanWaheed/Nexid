using Nexid.Auth.Password.Application.Features.Internal.Passwords;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Internal.Passwords;

/// <summary>POST <c>/internal/passwords/{userId:guid}/invitation</c>: Send invitation e-mail.</summary>
public sealed class SendInvitationPasswords : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/passwords/{userId:guid}/invitation", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SendInvitationCommandPasswords(userId), ct).ToHttpResultAsync());
    }
}
