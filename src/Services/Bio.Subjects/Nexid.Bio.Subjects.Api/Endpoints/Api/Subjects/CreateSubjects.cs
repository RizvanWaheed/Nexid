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

/// <summary>POST <c>/v1/biometrics/subjects</c>: register a subject (no user link through the API).</summary>
public sealed class CreateSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup("/v1/biometrics/subjects");
        group.MapPost("/", async (CreateSubjectInputContracts body, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var subject = await dispatcher.SendAsync(new CreateCommandSubjects(body, CallerSecurity.Of(http.User), AllowUserLink: false), ct);
            return Results.Created($"/v1/biometrics/subjects/{subject.Id}", subject);
        })
            .RequireAuthorization(BiometricPoliciesSecurity.Enroll);
    }
}
