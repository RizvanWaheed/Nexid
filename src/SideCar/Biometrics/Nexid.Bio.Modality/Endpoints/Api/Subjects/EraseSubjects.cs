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

namespace Nexid.Bio.Endpoints.Api.Subjects;

/// <summary>DELETE <c>/v1/biometrics/{slug}/subjects/{subjectId}</c>: erase all of a subject's templates in this modality (the subject stays registered).</summary>
public sealed class EraseSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup(app.ModalityPrefix("/v1/biometrics"));
        group.MapDelete("/subjects/{subjectId:guid}", async (Guid subjectId, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            Results.Ok(new { deleted = await dispatcher.SendAsync(new EraseCommandSubjects(subjectId, CallerSecurity.Of(http.User)), ct) }))
            .RequireAuthorization(BiometricPoliciesSecurity.Admin);
    }
}
