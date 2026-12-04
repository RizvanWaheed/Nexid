using Nexid.Auth.Federation.Application.Features.Account.ExternalLogins;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Account.ExternalLogins;

/// <summary>GET <c>/api/account/external-logins</c>: List external logins.</summary>
public sealed class QueryExternalLogins : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/external-logins");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryExternalLogins(), ct));
    }
}
