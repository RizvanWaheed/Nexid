using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Public.HomeRealm;

/// <summary>POST <c>/api/auth/discover</c>: Home-realm discovery: where should this e-mail address sign in.</summary>
public sealed record DiscoverQueryHomeRealm(DiscoverRequestContracts Req) : IQueryCqrs<DiscoverResponseContracts>;
