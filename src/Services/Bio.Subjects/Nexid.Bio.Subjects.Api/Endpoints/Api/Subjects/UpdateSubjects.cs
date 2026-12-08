using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Bio.Subjects.Application.Features.Subjects;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Subjects.Api.Endpoints.Api.Subjects;

/// <summary>PATCH <c>/v1/biometrics/subjects/{id}</c>: rename, suspend or reactivate.</summary>
public sealed class UpdateSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup("/v1/biometrics/subjects");
        group.MapPatch("/{id:guid}", (Guid id, UpdateSubjectInputContracts body, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandSubjects(id, body, CallerSecurity.Of(http.User)), ct))
            .RequireAuthorization(BiometricPoliciesSecurity.Admin);
    }
}
