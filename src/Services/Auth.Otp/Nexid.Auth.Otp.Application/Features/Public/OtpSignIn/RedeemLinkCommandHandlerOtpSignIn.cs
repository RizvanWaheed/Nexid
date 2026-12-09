using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Services;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpSignIn;

/// <summary>Handles <see cref="RedeemLinkCommandOtpSignIn"/> (POST <c>/api/auth/otp/link/redeem</c>: Passwordless: sign in with a magic link.)</summary>
public sealed class RedeemLinkCommandHandlerOtpSignIn(ITenantContextTenancy tc, OtpChallengeService challenges, IAssertionIssuerSecurity assertions) : ICommandHandlerCqrs<RedeemLinkCommandOtpSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RedeemLinkCommandOtpSignIn command, CancellationToken ct)
    {
        var tenant = tc.Require();
        if (!tenant.SignInMethods.MagicLinks) return OutcomeCqrs.Problem(403, "method_not_allowed", "This sign-in method is not available.");
        var challenge = await challenges.RedeemLinkAsync(command.Req.Token, command.Req.FlowSecret, tenant.SignInMethods.MagicLinkSameBrowser, ct);
        if (challenge is not { UserId: Guid userId })
            return OutcomeCqrs.Problem(400, "invalid_link", "This sign-in link is invalid, used, expired or was opened in another browser.");
        return OutcomeCqrs.Ok(new LinkRedeemResponseContracts(assertions.Issue(userId, tenant.Id, ["email"], AssertionStageSecurity.First), challenge.ReturnUrl));
    }
}
