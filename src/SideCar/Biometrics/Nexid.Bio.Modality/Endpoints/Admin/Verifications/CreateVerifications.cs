using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Features.Verifications;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Endpoints.Admin.Verifications;

/// <summary>POST <c>/api/admin/biometrics/{slug}/subjects/{subjectId}/verifications</c> (multipart): test a verification.</summary>
public sealed class CreateVerifications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup(app.ModalityPrefix("/api/admin/biometrics"));
        group.MapPost("/subjects/{subjectId:guid}/verifications", async (Guid subjectId, HttpRequest request, CurrentModalityService modality, ICurrentUserSecurity user, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var form = await CaptureFormHosting.ReadAsync(request, modality, ct);
            return await dispatcher.SendAsync(new CreateCommandVerifications(subjectId, form.Capture, $"user:{user.UserId}"), ct);
        })
            .DisableAntiforgery();
    }
}
