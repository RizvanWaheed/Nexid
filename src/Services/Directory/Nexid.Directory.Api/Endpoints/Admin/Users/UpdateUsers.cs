using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Features.Admin.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Users;

/// <summary>PUT <c>/api/admin/users/{id:guid}</c>: Update user.</summary>
public sealed class UpdateUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users");
        group.MapPut("/{id:guid}", (Guid id, AdminUpdateUserRequestContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandUsers(id, input), ct).ToHttpResultAsync());
    }
}
