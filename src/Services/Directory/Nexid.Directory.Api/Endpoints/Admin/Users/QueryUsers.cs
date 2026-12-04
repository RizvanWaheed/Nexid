using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.Users;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Users;

/// <summary>GET <c>/api/admin/users</c>: List users.</summary>
public sealed class QueryUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users");
        group.MapGet("/", (string? search, UserStatusDomain? status, AdminRoleDomain? adminRole, int? page, int? pageSize, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryUsers(search, status, adminRole, page, pageSize), ct));
    }
}
