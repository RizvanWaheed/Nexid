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

namespace Nexid.Bio.Endpoints.Admin.Subjects;

/// <summary>DELETE <c>/api/admin/biometrics/{slug}/subjects/{subjectId}/templates</c>: erase a subject in this modality.</summary>
public sealed class EraseSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup(app.ModalityPrefix("/api/admin/biometrics"));
        group.MapDelete("/subjects/{subjectId:guid}/templates", async (Guid subjectId, ICurrentUserSecurity user, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            Results.Ok(new { deleted = await dispatcher.SendAsync(new EraseCommandSubjects(subjectId, $"user:{user.UserId}"), ct) }));
    }
}
