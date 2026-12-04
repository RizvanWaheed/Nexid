using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Auth.Totp.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>Handles <see cref="GetTotpStatusQueryMfa"/> (GET <c>/api/account/mfa/totp</c>: Get authenticator app status).</summary>
public sealed class GetTotpStatusQueryHandlerMfa(ICurrentUserSecurity user, TotpService totp) : IQueryHandlerCqrs<GetTotpStatusQueryMfa, TotpStatusResponseContracts>
{
    public Task<TotpStatusResponseContracts> HandleAsync(GetTotpStatusQueryMfa query, CancellationToken ct)
    {
        return totp.GetStatusAsync(user.UserId, ct);
    }
}
