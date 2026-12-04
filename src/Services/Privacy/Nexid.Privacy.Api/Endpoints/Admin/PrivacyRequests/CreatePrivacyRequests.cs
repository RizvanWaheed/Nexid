using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Admin.PrivacyRequests;
using Nexid.Common.Hosting;

namespace Nexid.Privacy.Api.Endpoints.Admin.PrivacyRequests;

/// <summary>POST <c>/api/admin/privacy/requests</c>: Record a privacy request.</summary>
/// <remarks>Records a request received by other channels (e-mail, DPO, letter) and links it to an identity when possible.</remarks>
public sealed class CreatePrivacyRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/requests");
        group.MapPost("/", (RegisterDsarInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandPrivacyRequests(input), ct).ToHttpResultAsync());
    }
}
