using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Features.Keys;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Endpoints.Admin.Keys;

/// <summary>POST <c>/api/admin/biometrics/{slug}/keys/rewrap?batchSize=500</c>: re-encrypt templates with the active key.</summary>
public sealed class RewrapKeys : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup(app.ModalityPrefix("/api/admin/biometrics"));
        group.MapPost("/keys/rewrap", (int? batchSize, ICurrentUserSecurity user, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RewrapCommandKeys(batchSize ?? 500, $"user:{user.UserId}"), ct));
    }
}
