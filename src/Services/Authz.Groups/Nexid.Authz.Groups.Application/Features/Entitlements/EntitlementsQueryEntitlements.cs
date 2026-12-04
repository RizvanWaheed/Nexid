using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Authz.Groups.Application.Features.Entitlements;

/// <summary>POST <c>/internal/v1/entitlements</c>: Groups (transitive, dynamic included) and the permissions their grants give or deny.</summary>
public sealed record EntitlementsQueryEntitlements(EntitlementsRequestContracts Request) : IQueryCqrs<EngineEntitlementsContracts>;
