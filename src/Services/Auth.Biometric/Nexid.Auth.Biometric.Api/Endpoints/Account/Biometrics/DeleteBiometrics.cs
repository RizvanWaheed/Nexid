using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Biometric.Application.Features.Account.Biometrics;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Biometric.Api.Endpoints.Account.Biometrics;

/// <summary>DELETE <c>/api/account/biometrics/{modality}</c>: remove a biometric.</summary>
public sealed class DeleteBiometrics : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/biometrics");
        group.MapDelete("/{modality}", (string modality, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandBiometrics(modality.ToLowerInvariant()), ct).ToHttpResultAsync());
    }
}
