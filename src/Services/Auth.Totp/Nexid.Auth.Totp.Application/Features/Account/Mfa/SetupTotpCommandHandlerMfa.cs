using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Auth.Totp.Application.Services;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>Handles <see cref="SetupTotpCommandMfa"/> (POST <c>/api/account/mfa/totp/setup</c>: Start authenticator app set-up).</summary>
public sealed class SetupTotpCommandHandlerMfa(ICurrentUserSecurity user, ITenantContextTenancy tc, IDirectoryClientClientContracts directory, TotpService totp) : ICommandHandlerCqrs<SetupTotpCommandMfa, TotpSetupResponseContracts>
{
    public async Task<TotpSetupResponseContracts> HandleAsync(SetupTotpCommandMfa command, CancellationToken ct)
    {
        var profile = await directory.GetUserAsync(user.UserId, ct) ?? throw new NotFoundExceptionDomain("User");
        return await totp.BeginSetupAsync(profile, tc.Require(), ct);
    }
}
