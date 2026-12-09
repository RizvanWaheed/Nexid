using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Features.Templates;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Endpoints.Internal.Templates;

/// <summary>DELETE <c>/internal/biometrics/{slug}/subjects/{subjectId}/templates/{templateId}</c>.</summary>
public sealed class DeleteTemplates : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup(app.ModalityPrefix("/internal/biometrics"));
        group.MapDelete("/subjects/{subjectId:guid}/templates/{templateId:guid}", async (Guid subjectId, Guid templateId, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            await dispatcher.SendAsync(new DeleteCommandTemplates(subjectId, templateId, CallerSecurity.Of(http.User)), ct);
            return Results.NoContent();
        });
    }
}
