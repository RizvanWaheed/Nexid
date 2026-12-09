using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Features.Subjects;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Endpoints.Internal.Subjects;

/// <summary>DELETE <c>/internal/biometrics/{slug}/subjects/{subjectId}/templates</c>.</summary>
public sealed class EraseSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup(app.ModalityPrefix("/internal/biometrics"));
        group.MapDelete("/subjects/{subjectId:guid}/templates", async (Guid subjectId, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            Results.Ok(new { deleted = await dispatcher.SendAsync(new EraseCommandSubjects(subjectId, CallerSecurity.Of(http.User)), ct) }));
    }
}
