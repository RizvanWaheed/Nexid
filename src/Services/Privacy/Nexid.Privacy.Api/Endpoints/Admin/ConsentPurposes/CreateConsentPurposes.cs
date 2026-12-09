using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

namespace Nexid.Privacy.Api.Endpoints.Admin.ConsentPurposes;

/// <summary>POST <c>/api/admin/privacy/purposes</c>: Add a processing purpose.</summary>
public sealed class CreateConsentPurposes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/purposes");
        group.MapPost("/", (ConsentPurposeInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandConsentPurposes(input), ct).ToHttpResultAsync());
    }
}
