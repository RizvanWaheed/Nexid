using Nexid.Auth.Password.Application.Features.Account.Passwords;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Account.Passwords;

/// <summary>GET <c>/api/account/password</c>: Get password status.</summary>
public sealed class GetStatusPasswords : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/password");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetStatusQueryPasswords(), ct));
    }
}
