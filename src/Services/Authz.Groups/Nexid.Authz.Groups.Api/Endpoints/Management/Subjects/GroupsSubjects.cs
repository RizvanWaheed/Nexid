using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.Groups.Application.Features.Check;
using Nexid.Authz.Groups.Application.Features.Grants;
using Nexid.Authz.Groups.Application.Features.Groups;
using Nexid.Authz.Groups.Application.Features.Members;
using Nexid.Authz.Groups.Application.Features.Subjects;
using Nexid.Authz.Groups.Application.Features.Sync;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Groups.Api.Endpoints.Management.Subjects;

/// <summary>GET <c>/v1/groups/subjects/{subject}/groups</c>: Groups of a subject with membership paths</summary>
public sealed class GroupsSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/subjects/{subject}/groups", (string subject, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new SubjectGroupsQuerySubjects(subject), ct))
            .WithName("groups.subjects.groups")
            .WithSummary("Groups of a subject with membership paths");
}
