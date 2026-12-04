using Nexid.Auth.Totp.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>Handles <see cref="DisableTotpCommandMfa"/> (DELETE <c>/api/account/mfa/totp</c>: Remove the authenticator app).</summary>
public sealed class DisableTotpCommandHandlerMfa(ICurrentUserSecurity user, TotpService totp) : ICommandHandlerCqrs<DisableTotpCommandMfa, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DisableTotpCommandMfa command, CancellationToken ct)
    {
        if (!user.HasMfa) return OutcomeCqrs.Problem(403, "step_up_required", "Verify with a second factor before removing it.");
        await totp.RemoveAsync(user.UserId, "user_removed", ct);
        return OutcomeCqrs.NoContent();
    }
}
