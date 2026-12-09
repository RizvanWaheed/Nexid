using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Bio.Subjects.Application.Features.Modalities;

namespace Nexid.Bio.Subjects.Api.Endpoints.Api.Modalities;

/// <summary>GET <c>/v1/biometrics/modalities</c>: capabilities of every modality.</summary>
public sealed class ListModalities : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup("/v1/biometrics/modalities");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListQueryModalities(), ct))
            .RequireAuthorization(BiometricPoliciesSecurity.Read);
    }
}
