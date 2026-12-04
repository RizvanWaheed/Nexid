using Nexid.Common.Cqrs;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

/// <summary>DELETE <c>/v1/rbac/roles/{name}?force=</c>: Delete a role; <c>force</c> also revokes its assignments.</summary>
public sealed record DeleteRoleCommandRoles(string Name, bool Force) : ICommandCqrs<OutcomeCqrs>;
