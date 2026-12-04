using Nexid.Auth.Password.Application.Features.Admin.UserPasswords;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Admin.UserPasswords;

/// <summary>POST <c>/api/admin/users/{userId:guid}/password/unlock</c>: Unlock a locked-out account.</summary>
public sealed class UnlockUserPasswords : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users/{userId:guid}/password");
        group.MapPost("/unlock", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UnlockCommandUserPasswords(userId), ct).ToHttpResultAsync());
    }
}
