using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Features.Identifications;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Endpoints.Api.Identifications;

/// <summary>POST <c>/v1/biometrics/{slug}/identifications</c> (multipart): 1:N identification.</summary>
public sealed class CreateIdentifications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup(app.ModalityPrefix("/v1/biometrics"));
        group.MapPost("/identifications", async (HttpRequest request, CurrentModalityService modality, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var form = await CaptureFormHosting.ReadAsync(request, modality, ct);
            return await dispatcher.SendAsync(new CreateCommandIdentifications(form.Capture, form.Int("maxCandidates"), CallerSecurity.Of(request.HttpContext.User)), ct);
        })
            .RequireAuthorization(BiometricPoliciesSecurity.Identify)
            .DisableAntiforgery();
    }
}
