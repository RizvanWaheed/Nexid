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

/// <summary>PATCH <c>/api/admin/biometrics/subjects/{id}</c>.</summary>
public sealed class UpdateSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/biometrics/subjects");
        group.MapPatch("/{id:guid}", (Guid id, UpdateSubjectInputContracts body, ICurrentUserSecurity user, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandSubjects(id, body, $"user:{user.UserId}"), ct));
    }
}
