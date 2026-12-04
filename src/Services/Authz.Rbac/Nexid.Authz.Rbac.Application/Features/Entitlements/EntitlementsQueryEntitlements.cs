using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Authz.Rbac.Application.Features.Entitlements;

/// <summary>POST <c>/internal/v1/entitlements</c>: Roles (inheritance expanded) and permissions of a subject and its groups, every scope.</summary>
public sealed record EntitlementsQueryEntitlements(EntitlementsRequestContracts Request) : IQueryCqrs<EngineEntitlementsContracts>;
