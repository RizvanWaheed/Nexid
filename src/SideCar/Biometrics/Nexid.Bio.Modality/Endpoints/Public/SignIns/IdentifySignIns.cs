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

/// <summary>POST <c>/api/auth/biometric/{slug}/identify</c> (multipart: images): sign in by this biometric alone.</summary>
public sealed class IdentifySignIns : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup(app.ModalityPrefix("/api/auth/biometric"));
        group.MapPost("/identify", async (HttpRequest request, CurrentModalityService modality, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var form = await CaptureFormHosting.ReadAsync(request, modality, ct);
            return await dispatcher.SendAsync(new IdentifyCommandSignIns(form.Capture), ct).ToHttpResultAsync();
        })
            .DisableAntiforgery();
    }
}
