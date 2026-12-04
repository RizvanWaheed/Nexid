using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Entitlements;

/// <summary>POST <c>/internal/entitlements/revoke</c>: Revoke an entitlement.</summary>
public sealed record RevokeCommandEntitlements(RevokeEntitlementRequestContracts Request) : ICommandCqrs<OutcomeCqrs>;
