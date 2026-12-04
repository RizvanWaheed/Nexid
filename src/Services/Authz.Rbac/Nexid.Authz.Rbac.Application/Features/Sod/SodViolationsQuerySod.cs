using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Sod;

/// <summary>GET <c>/v1/rbac/sod/violations</c>: Direct assignments that break a constraint (group-inherited roles are not expanded here).</summary>
public sealed record SodViolationsQuerySod : IQueryCqrs<IReadOnlyList<SodViolationViewContracts>>;
