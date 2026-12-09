using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Internal.Approvals;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Internal.Approvals;

/// <summary>POST <c>/internal/otp/approvals</c>: Reach a user about a client's backchannel authentication request (CIBA).</summary>
public sealed class NotifyApprovals : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/otp");
        group.MapPost("/approvals", (ApprovalNotifyRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new NotifyCommandApprovals(request), ct));
    }
}
