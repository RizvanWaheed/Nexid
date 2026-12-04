using Nexid.Common.Cqrs;

namespace Nexid.Authz.Rbac.Application.Features.Assignments;

/// <summary>DELETE <c>/v1/rbac/assignments/{id}</c>: Revoke a role assignment.</summary>
public sealed record RevokeAssignmentCommandAssignments(Guid Id) : ICommandCqrs<OutcomeCqrs>;
