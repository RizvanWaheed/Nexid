using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Account.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Account.Profile;

/// <summary>GET <c>/api/account/me</c>: Get my profile.</summary>
public sealed class GetProfile : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapGet("/me", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryProfile(), ct));
    }
}
