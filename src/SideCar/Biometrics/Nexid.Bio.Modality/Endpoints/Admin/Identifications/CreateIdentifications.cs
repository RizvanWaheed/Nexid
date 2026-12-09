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

namespace Nexid.Bio.Endpoints.Admin.Identifications;

/// <summary>POST <c>/api/admin/biometrics/{slug}/identifications</c> (multipart): search the tenant gallery.</summary>
public sealed class CreateIdentifications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup(app.ModalityPrefix("/api/admin/biometrics"));
        group.MapPost("/identifications", async (HttpRequest request, CurrentModalityService modality, ICurrentUserSecurity user, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var form = await CaptureFormHosting.ReadAsync(request, modality, ct);
            return await dispatcher.SendAsync(new CreateCommandIdentifications(form.Capture, form.Int("maxCandidates"), $"user:{user.UserId}"), ct);
        })
            .DisableAntiforgery();
    }
}
