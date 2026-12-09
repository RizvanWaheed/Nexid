using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Biometric.Application.Features.Internal.PrivacyExports;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Biometric.Api.Endpoints.Internal.PrivacyExports;

/// <summary>GET <c>/internal/privacy/export/{userId}</c>: the user's biometric factors.</summary>
public sealed class ExportUserDataPrivacyExports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/privacy/export/{userId:guid}", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ExportUserDataQueryPrivacyExports(userId), ct));
    }
}
