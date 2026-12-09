using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Account.Consents;

namespace Nexid.Privacy.Api.Endpoints.Account.Consents;

/// <summary>GET <c>/api/account/privacy/consents/pending</c>: Purposes to ask about after sign-in.</summary>
public sealed class PendingConsents : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/privacy/consents");
        group.MapGet("/pending", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new PendingQueryConsents(), ct));
    }
}
