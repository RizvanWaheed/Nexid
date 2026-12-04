using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Features.Account.AccessRequests;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Account.AccessRequests;

/// <summary>POST <c>/api/account/access-requests</c>: Request access.</summary>
public sealed class CreateAccessRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapPost("/access-requests", (AccessRequestInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandAccessRequests(input), ct).ToHttpResultAsync());
    }
}
