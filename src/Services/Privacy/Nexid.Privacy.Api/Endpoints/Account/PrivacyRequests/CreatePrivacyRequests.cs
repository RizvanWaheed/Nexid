using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Account.PrivacyRequests;
using Nexid.Common.Hosting;

namespace Nexid.Privacy.Api.Endpoints.Account.PrivacyRequests;

/// <summary>POST <c>/api/account/privacy/requests</c>: Submit a privacy request.</summary>
public sealed class CreatePrivacyRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/privacy");
        group.MapPost("/requests", (DsarInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandPrivacyRequests(input), ct).ToHttpResultAsync());
    }
}
