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

/// <summary>DELETE <c>/api/admin/biometrics/subjects/{id}</c>.</summary>
public sealed class DeleteSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/biometrics/subjects");
        group.MapDelete("/{id:guid}", async (Guid id, ICurrentUserSecurity user, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            await dispatcher.SendAsync(new DeleteCommandSubjects(id, $"user:{user.UserId}"), ct);
            return Results.Accepted();
        });
    }
}
