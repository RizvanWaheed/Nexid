using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Biometric.Application.Features.Public.BiometricSignIn;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Biometric.Api.Endpoints.Public.BiometricSignIn;

/// <summary>GET <c>/api/auth/biometric/options</c>: biometric sign-in offered here.</summary>
public sealed class OptionsBiometricSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/biometric");
        group.MapGet("/options", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new OptionsQueryBiometricSignIn(), ct));
    }
}
