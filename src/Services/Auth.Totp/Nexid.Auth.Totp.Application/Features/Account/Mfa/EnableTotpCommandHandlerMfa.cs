using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Auth.Totp.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>Handles <see cref="EnableTotpCommandMfa"/> (POST <c>/api/account/mfa/totp/enable</c>: Confirm and enable the authenticator app).</summary>
public sealed class EnableTotpCommandHandlerMfa(ICurrentUserSecurity user, TotpService totp, IPendingTokenServiceSecurity pending, IAssertionIssuerSecurity assertions) : ICommandHandlerCqrs<EnableTotpCommandMfa, EnableTotpResponseContracts>
{
    public async Task<EnableTotpResponseContracts> HandleAsync(EnableTotpCommandMfa command, CancellationToken ct)
    {
        var req = command.Req;
        var codes = await totp.EnableAsync(user.UserId, req.Code, ct);
        string? assertion = null;
        if (!string.IsNullOrEmpty(req.PendingToken))
        {
            var p = await pending.RequireAsync(req.PendingToken, user.TenantId);
            if (p.UserId != user.UserId) throw new ForbiddenExceptionDomain("The pending sign-in belongs to another user.");
            assertion = assertions.Issue(p.UserId, p.TenantId, ["otp"], AssertionStageSecurity.Second, p.PendingId);
        }
        return new EnableTotpResponseContracts(codes, assertion);
    }
}
