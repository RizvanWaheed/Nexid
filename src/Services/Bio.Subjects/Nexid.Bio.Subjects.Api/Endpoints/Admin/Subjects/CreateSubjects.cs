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

namespace Nexid.Bio.Subjects.Api.Endpoints.Admin.Subjects;

/// <summary>POST <c>/api/admin/biometrics/subjects</c>: register a subject, optionally linked to a user.</summary>
public sealed class CreateSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/biometrics/subjects");
        group.MapPost("/", async (CreateSubjectInputContracts body, ICurrentUserSecurity user, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var subject = await dispatcher.SendAsync(new CreateCommandSubjects(body, $"user:{user.UserId}", AllowUserLink: true), ct);
            return Results.Created($"/api/admin/biometrics/subjects/{subject.Id}", subject);
        });
    }
}
