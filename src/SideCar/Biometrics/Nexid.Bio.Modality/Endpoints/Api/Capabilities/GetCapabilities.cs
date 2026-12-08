using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Features.Capabilities;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Endpoints.Api.Capabilities;

/// <summary>GET <c>/v1/biometrics/{slug}/capabilities</c>: what this modality accepts.</summary>
public sealed class GetCapabilities : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup(app.ModalityPrefix("/v1/biometrics"));
        group.MapGet("/capabilities", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetQueryCapabilities(), ct))
            .RequireAuthorization(BiometricPoliciesSecurity.Read);
    }
}
