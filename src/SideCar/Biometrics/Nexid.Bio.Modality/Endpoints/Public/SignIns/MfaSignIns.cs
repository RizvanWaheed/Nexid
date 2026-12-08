using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Bio.Features.SignIns;
using Nexid.Bio.Hosting;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Endpoints.Public.SignIns;

/// <summary>POST <c>/api/auth/biometric/{slug}/mfa</c> (multipart: pendingToken, images): biometric second factor or step-up.</summary>
public sealed class MfaSignIns : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup(app.ModalityPrefix("/api/auth/biometric"));
        group.MapPost("/mfa", async (HttpRequest request, CurrentModalityService modality, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var form = await CaptureFormHosting.ReadAsync(request, modality, ct);
            return await dispatcher.SendAsync(new MfaCommandSignIns(form.Fields["pendingToken"].ToString(), form.Capture), ct).ToHttpResultAsync();
        })
            .DisableAntiforgery();
    }
}
