using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.OAuth.Infrastructure.Features.Internal.PrivacyExports;
using OpenIddict.Abstractions;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Internal.PrivacyExports;

/// <summary>GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service.</summary>
public sealed class ExportUserDataPrivacyExports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/privacy/export/{userId:guid}", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ExportUserDataQueryPrivacyExports(userId), ct));
    }
}
