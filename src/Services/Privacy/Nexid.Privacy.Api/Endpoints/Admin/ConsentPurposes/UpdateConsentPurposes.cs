using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

namespace Nexid.Privacy.Api.Endpoints.Admin.ConsentPurposes;

/// <summary>PUT <c>/api/admin/privacy/purposes/{id:guid}</c>: Change a purpose (optionally asking every user again).</summary>
public sealed class UpdateConsentPurposes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/purposes");
        group.MapPut("/{id:guid}", (Guid id, ConsentPurposeInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandConsentPurposes(id, input), ct).ToHttpResultAsync());
    }
}
