using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

namespace Nexid.Privacy.Api.Endpoints.Admin.ConsentPurposes;

/// <summary>DELETE <c>/api/admin/privacy/purposes/{id:guid}</c>: Retire a purpose (its consent records are kept).</summary>
public sealed class RetireConsentPurposes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/purposes");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RetireCommandConsentPurposes(id), ct).ToHttpResultAsync());
    }
}
