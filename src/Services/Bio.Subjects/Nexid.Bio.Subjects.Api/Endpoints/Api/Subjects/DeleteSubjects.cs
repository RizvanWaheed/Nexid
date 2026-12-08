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

/// <summary>DELETE <c>/v1/biometrics/subjects/{id}</c>: erase the subject and all its templates (202, asynchronous).</summary>
public sealed class DeleteSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup("/v1/biometrics/subjects");
        group.MapDelete("/{id:guid}", async (Guid id, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            await dispatcher.SendAsync(new DeleteCommandSubjects(id, CallerSecurity.Of(http.User)), ct);
            return Results.Accepted();
        })
            .RequireAuthorization(BiometricPoliciesSecurity.Admin);
    }
}
