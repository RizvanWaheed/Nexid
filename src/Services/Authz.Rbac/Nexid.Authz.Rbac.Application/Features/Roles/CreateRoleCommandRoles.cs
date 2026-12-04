using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

/// <summary>POST <c>/v1/rbac/roles</c>: Create a role.</summary>
public sealed record CreateRoleCommandRoles(RoleInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
