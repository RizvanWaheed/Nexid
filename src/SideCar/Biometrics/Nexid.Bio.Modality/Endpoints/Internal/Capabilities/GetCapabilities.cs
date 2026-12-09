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

namespace Nexid.Bio.Endpoints.Internal.Capabilities;

/// <summary>GET <c>/internal/biometrics/{slug}/capabilities</c>.</summary>
public sealed class GetCapabilities : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup(app.ModalityPrefix("/internal/biometrics"));
        group.MapGet("/capabilities", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetQueryCapabilities(), ct));
    }
}
