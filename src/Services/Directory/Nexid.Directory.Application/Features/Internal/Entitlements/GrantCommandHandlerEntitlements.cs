using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.Entitlements;

/// <summary>Handles <see cref="GrantCommandEntitlements"/> (POST <c>/internal/entitlements/grant</c>: Grant an entitlement).</summary>
public sealed class GrantCommandHandlerEntitlements(EntitlementService entitlements) : ICommandHandlerCqrs<GrantCommandEntitlements, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GrantCommandEntitlements command, CancellationToken ct)
    {
        var request = command.Request;
        await entitlements.GrantAsync(request, ct);
        return OutcomeCqrs.NoContent();
    }
}
