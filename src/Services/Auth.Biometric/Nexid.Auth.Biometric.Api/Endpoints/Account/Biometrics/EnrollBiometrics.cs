using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Biometric.Application.Features.Account.Biometrics;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Biometric.Api.Endpoints.Account.Biometrics;

/// <summary>POST <c>/api/account/biometrics/{modality}</c> (multipart): enroll a biometric.</summary>
public sealed class EnrollBiometrics : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/biometrics");
        group.MapPost("/{modality}", async (string modality, HttpRequest request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var (capture, _) = await BiometricFormReader.ReadAsync(request, ct);
            return await dispatcher.SendAsync(new EnrollCommandBiometrics(modality.ToLowerInvariant(), capture), ct).ToHttpResultAsync();
        })
            .DisableAntiforgery();
    }
}
