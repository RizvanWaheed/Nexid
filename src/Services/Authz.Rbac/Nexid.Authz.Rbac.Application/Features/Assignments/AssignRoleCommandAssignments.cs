using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Assignments;

/// <summary>POST <c>/v1/rbac/assignments</c>: Assign a role to a user, client or group at a scope.</summary>
public sealed record AssignRoleCommandAssignments(AssignmentInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
