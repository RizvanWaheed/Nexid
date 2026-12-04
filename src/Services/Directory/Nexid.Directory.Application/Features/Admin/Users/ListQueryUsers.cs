using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;
using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>GET <c>/api/admin/users</c>: List users.</summary>
public sealed record ListQueryUsers(string? Search, UserStatusDomain? Status, AdminRoleDomain? AdminRole, int? Page, int? PageSize) : IQueryCqrs<PagedContracts<UserListItemContracts>>;
