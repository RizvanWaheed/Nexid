using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.AppAssignments;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/assignments</c>: List assignments of application.</summary>
public sealed record ListQueryAppAssignments(Guid AppId) : IQueryCqrs<List<AssignmentViewContracts>>;
