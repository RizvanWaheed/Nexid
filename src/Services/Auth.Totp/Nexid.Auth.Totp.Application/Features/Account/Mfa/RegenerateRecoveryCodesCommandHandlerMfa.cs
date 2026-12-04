using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Auth.Totp.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>Handles <see cref="RegenerateRecoveryCodesCommandMfa"/> (POST <c>/api/account/mfa/recovery-codes</c>: Create recovery code).</summary>
public sealed class RegenerateRecoveryCodesCommandHandlerMfa(ICurrentUserSecurity user, TotpService totp) : ICommandHandlerCqrs<RegenerateRecoveryCodesCommandMfa, RecoveryCodesResponseContracts>
{
    public async Task<RecoveryCodesResponseContracts> HandleAsync(RegenerateRecoveryCodesCommandMfa command, CancellationToken ct)
    {
        return new RecoveryCodesResponseContracts(await totp.RegenerateRecoveryCodesAsync(user.UserId, ct));
    }
}
