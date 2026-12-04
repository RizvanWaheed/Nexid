using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>DELETE <c>/api/admin/groups/{id:guid}/roles/{assignmentId:guid}</c>: Remove role from group.</summary>
public sealed record RemoveRoleCommandGroups(Guid Id, Guid AssignmentId) : ICommandCqrs<OutcomeCqrs>;
