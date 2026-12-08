using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Features.Enrollments;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Endpoints.Internal.Enrollments;

/// <summary>POST <c>/internal/biometrics/{slug}/subjects/{subjectId}/enrollments</c> (multipart): self-service enrollment relayed by the sign-in service.</summary>
public sealed class CreateEnrollments : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup(app.ModalityPrefix("/internal/biometrics"));
        group.MapPost("/subjects/{subjectId:guid}/enrollments", async (Guid subjectId, HttpRequest request, CurrentModalityService modality, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var form = await CaptureFormHosting.ReadAsync(request, modality, ct);
            var result = await dispatcher.SendAsync(new CreateCommandEnrollments(subjectId, form.Capture, CallerSecurity.Of(request.HttpContext.User)), ct);
            return Results.Created($"{request.PathBase}{request.Path.Value!.Replace("/enrollments", $"/templates/{result.TemplateId}")}", result);
        })
            .DisableAntiforgery();
    }
}
