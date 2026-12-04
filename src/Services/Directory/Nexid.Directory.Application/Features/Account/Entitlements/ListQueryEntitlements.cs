using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Account.Entitlements;

/// <summary>GET <c>/api/account/entitlements</c>: List my groups and roles.</summary>
public sealed record ListQueryEntitlements : IQueryCqrs<List<EntitlementViewContracts>>;
