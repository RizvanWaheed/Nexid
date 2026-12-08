using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Bio.Subjects.Application.Features.Subjects;

namespace Nexid.Bio.Subjects.Api.Endpoints.Api.Subjects;

/// <summary>PATCH <c>/v1/biometrics/subjects/{id}/status</c> <c>{"status":"Suspended"}</c>: suspend or reactivate.</summary>
public sealed class ChangeStatusSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup("/v1/biometrics/subjects");
        group.MapPatch("/{id:guid}/status", (Guid id, UpdateSubjectInputContracts body, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandSubjects(id, body with { DisplayName = null }, CallerSecurity.Of(http.User)), ct))
            .RequireAuthorization(BiometricPoliciesSecurity.Admin);
    }
}
