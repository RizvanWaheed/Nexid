using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Account.AccessRequests;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Account.AccessRequests;

/// <summary>POST <c>/api/account/access-requests/{id:guid}/cancel</c>: Cancel access request.</summary>
public sealed class CancelAccessRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapPost("/access-requests/{id:guid}/cancel", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CancelCommandAccessRequests(id), ct).ToHttpResultAsync());
    }
}
