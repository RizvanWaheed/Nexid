using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

/// <summary>GET <c>/v1/rbac/roles?search=&amp;permission=</c>: Roles, optionally those granting a permission.</summary>
public sealed record ListRolesQueryRoles(string? Search, string? Permission) : IQueryCqrs<IReadOnlyList<RoleViewContracts>>;
