using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.Entitlements;

/// <summary>Handles <see cref="RevokeCommandEntitlements"/> (POST <c>/internal/entitlements/revoke</c>: Revoke an entitlement).</summary>
public sealed class RevokeCommandHandlerEntitlements(EntitlementService entitlements) : ICommandHandlerCqrs<RevokeCommandEntitlements, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RevokeCommandEntitlements command, CancellationToken ct)
    {
        var request = command.Request;
        await entitlements.RevokeAsync(request, ct);
        return OutcomeCqrs.NoContent();
    }
}
