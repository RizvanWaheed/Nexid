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

/// <summary>Handles <see cref="VerifyEmailCommandOtpSignIn"/> (POST <c>/api/auth/otp/email/verify</c>: Passwordless: sign in with the e-mailed code.)</summary>
public sealed class VerifyEmailCommandHandlerOtpSignIn(ITenantContextTenancy tc, OtpChallengeService challenges, IAssertionIssuerSecurity assertions) : ICommandHandlerCqrs<VerifyEmailCommandOtpSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(VerifyEmailCommandOtpSignIn command, CancellationToken ct)
    {
        var tenant = tc.Require();
        if (!tenant.SignInMethods.EmailCodes) return OutcomeCqrs.Problem(403, "method_not_allowed", "This sign-in method is not available.");
        var challenge = await challenges.VerifyCodeAsync(command.Req.FlowId, command.Req.Code, OtpPurpose.SignIn, ct);
        if (challenge is not { UserId: Guid userId, Channel: OtpChannel.Email })
            return OutcomeCqrs.Problem(400, "invalid_code", "That code is not valid or has expired.");
        return OutcomeCqrs.Ok(new AssertionResponseContracts(assertions.Issue(userId, tenant.Id, ["otp", "email"], AssertionStageSecurity.First)));
    }
}
