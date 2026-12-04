using Nexid.Audit.Application.Features.Internal.PrivacyExports;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Internal.PrivacyExports;

/// <summary>GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service.</summary>
/// <remarks>The chain is immutable and retained under a legal-obligation basis; the subject receives a copy of the entries about them.</remarks>
public sealed class ExportUserDataPrivacyExports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/privacy/export/{userId:guid}", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ExportUserDataQueryPrivacyExports(userId), ct));
    }
}
