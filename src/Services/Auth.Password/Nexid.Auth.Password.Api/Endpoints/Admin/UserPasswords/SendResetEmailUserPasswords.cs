using Nexid.Auth.Password.Application.Features.Admin.UserPasswords;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Admin.UserPasswords;

/// <summary>POST <c>/api/admin/users/{userId:guid}/password/reset-email</c>: Send a password reset e-mail.</summary>
public sealed class SendResetEmailUserPasswords : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users/{userId:guid}/password");
        group.MapPost("/reset-email", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SendResetEmailCommandUserPasswords(userId), ct).ToHttpResultAsync());
    }
}
