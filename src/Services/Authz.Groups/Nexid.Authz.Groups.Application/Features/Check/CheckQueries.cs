using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Authz.Groups.Application.Features.Check;

/// <summary>POST <c>/v1/groups/check</c> and <c>/internal/v1/check</c>: Evaluate one request with group grants only.</summary>
public sealed record CheckQueryCheck(EngineCheckRequestContracts Request) : IQueryCqrs<EngineDecisionContracts>;

/// <summary>POST <c>/internal/v1/check/batch</c>.</summary>
public sealed record BatchCheckQueryCheck(EngineBatchRequestContracts Request) : IQueryCqrs<EngineBatchResponseContracts>;

/// <summary>POST <c>/internal/v1/facts/groups</c>: Group names of a subject (static, nested and dynamic).</summary>
public sealed record GroupsOfQueryCheck(GroupsOfRequestContracts Request) : IQueryCqrs<NamesResponseContracts>;
