using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Public.Onboarding;

/// <summary>GET <c>/api/onboarding/regions</c>: Regions a new organisation can be created in (data residency).</summary>
public sealed record RegionsQueryOnboarding : IQueryCqrs<IReadOnlyList<RegionViewContracts>>;
