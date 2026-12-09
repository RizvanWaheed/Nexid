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

namespace Nexid.Bio.Endpoints.Api.Templates;

/// <summary>DELETE <c>/v1/biometrics/{slug}/subjects/{subjectId}/templates/{templateId}</c>.</summary>
public sealed class DeleteTemplates : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup(app.ModalityPrefix("/v1/biometrics"));
        group.MapDelete("/subjects/{subjectId:guid}/templates/{templateId:guid}", async (Guid subjectId, Guid templateId, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            await dispatcher.SendAsync(new DeleteCommandTemplates(subjectId, templateId, CallerSecurity.Of(http.User)), ct);
            return Results.NoContent();
        })
            .RequireAuthorization(BiometricPoliciesSecurity.Enroll);
    }
}
