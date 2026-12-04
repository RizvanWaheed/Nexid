using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Rbac.Application.Contracts;
using Nexid.Authz.Rbac.Application.Features.Assignments;
using Nexid.Authz.Rbac.Application.Features.Check;
using Nexid.Authz.Rbac.Application.Features.Roles;
using Nexid.Authz.Rbac.Application.Features.Sod;
using Nexid.Authz.Rbac.Application.Features.Subjects;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Rbac.Api.Endpoints.Management.Subjects;

/// <summary>GET <c>/v1/rbac/subjects/{subject}/access</c>: Roles and permissions of a subject at a scope</summary>
public sealed class AccessSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/subjects/{subject}/access", (string subject, string? scope, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new SubjectAccessQuerySubjects(subject, scope), ct))
            .WithName("rbac.subjects.access")
            .WithSummary("Roles and permissions of a subject at a scope");
}
