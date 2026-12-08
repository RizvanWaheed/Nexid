using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Biometric.Application.Features.Account.Biometrics;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Biometric.Api.Endpoints.Account.Biometrics;

/// <summary>GET <c>/api/account/biometrics</c>: my biometrics.</summary>
public sealed class ListBiometrics : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/biometrics");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListQueryBiometrics(), ct));
    }
}
