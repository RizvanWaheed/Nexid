using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

/// <summary>GET <c>/v1/rbac/roles/{name}</c>.</summary>
public sealed record GetRoleQueryRoles(string Name) : IQueryCqrs<RoleViewContracts?>;
