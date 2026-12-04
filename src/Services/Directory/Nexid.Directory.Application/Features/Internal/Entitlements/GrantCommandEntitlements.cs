using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Entitlements;

/// <summary>POST <c>/internal/entitlements/grant</c>: Grant an entitlement.</summary>
public sealed record GrantCommandEntitlements(GrantEntitlementRequestContracts Request) : ICommandCqrs<OutcomeCqrs>;
