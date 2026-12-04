using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

/// <summary>PUT <c>/v1/rbac/roles/{name}</c>: Replace a role's description, permissions and inheritance (the name cannot change).</summary>
public sealed record UpdateRoleCommandRoles(string Name, RoleInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
