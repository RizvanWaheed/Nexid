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

/// <summary>POST <c>/api/auth/biometric/{slug}/sign-in</c> (multipart: login, images): user name + biometric.</summary>
public sealed class VerifySignIns : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup(app.ModalityPrefix("/api/auth/biometric"));
        group.MapPost("/sign-in", async (HttpRequest request, CurrentModalityService modality, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var form = await CaptureFormHosting.ReadAsync(request, modality, ct);
            return await dispatcher.SendAsync(new VerifyCommandSignIns(form.Fields["login"].ToString(), form.Capture), ct).ToHttpResultAsync();
        })
            .DisableAntiforgery();
    }
}
