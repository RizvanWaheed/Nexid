using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>GET <c>/api/admin/users/{id:guid}/entitlements</c>: List entitlements of user.</summary>
public sealed record GetEntitlementsQueryUsers(Guid Id) : IQueryCqrs<List<EntitlementViewContracts>>;
