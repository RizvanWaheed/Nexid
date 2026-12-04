using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>DELETE <c>/api/admin/users/{id:guid}/roles/{assignmentId:guid}</c>: Remove a role from user.</summary>
public sealed record RemoveRoleCommandUsers(Guid Id, Guid AssignmentId) : ICommandCqrs<OutcomeCqrs>;
