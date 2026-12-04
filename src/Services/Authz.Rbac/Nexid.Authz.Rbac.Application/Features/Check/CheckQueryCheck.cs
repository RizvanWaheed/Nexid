using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Authz.Rbac.Application.Features.Check;

/// <summary>POST <c>/v1/rbac/check</c> and <c>/internal/v1/check</c>: Evaluate one request with RBAC only.</summary>
public sealed record CheckQueryCheck(EngineCheckRequestContracts Request) : IQueryCqrs<EngineDecisionContracts>;

/// <summary>POST <c>/internal/v1/check/batch</c>.</summary>
public sealed record BatchCheckQueryCheck(EngineBatchRequestContracts Request) : IQueryCqrs<EngineBatchResponseContracts>;

/// <summary>POST <c>/internal/v1/facts/roles</c>: Roles of a subject (and its groups) at a scope, inheritance expanded.</summary>
public sealed record RolesOfQueryCheck(RolesOfRequestContracts Request) : IQueryCqrs<NamesResponseContracts>;
