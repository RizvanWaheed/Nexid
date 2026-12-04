using Nexid.Auth.Password.Application.Features.Internal.Passwords;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Internal.Passwords;

/// <summary>POST <c>/internal/passwords/{userId:guid}/confirmation-email</c>: Send confirmation e-mail.</summary>
public sealed class SendConfirmationEmailPasswords : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/passwords/{userId:guid}/confirmation-email", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SendConfirmationEmailCommandPasswords(userId), ct).ToHttpResultAsync());
    }
}
