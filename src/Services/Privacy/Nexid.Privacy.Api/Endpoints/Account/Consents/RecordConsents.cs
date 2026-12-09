using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Account.Consents;

namespace Nexid.Privacy.Api.Endpoints.Account.Consents;

/// <summary>PUT <c>/api/account/privacy/consents</c>: Grant or withdraw consent.</summary>
public sealed class RecordConsents : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/privacy/consents");
        group.MapPut("/", (ConsentChoicesInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RecordCommandConsents(input), ct).ToHttpResultAsync());
    }
}
