using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Sod;

/// <summary>GET <c>/v1/rbac/sod</c>.</summary>
public sealed record ListSodQuerySod : IQueryCqrs<IReadOnlyList<SodViewContracts>>;
