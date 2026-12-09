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

namespace Nexid.Auth.Otp.Application.Features.Account.OtpFactors;

/// <summary>Handles <see cref="ConfirmSmsCommandOtpFactors"/> (POST <c>/api/account/otp/sms/confirm</c>: Confirm the phone number with the code it received.)</summary>
public sealed class ConfirmSmsCommandHandlerOtpFactors(ICurrentUserSecurity me, ITenantContextTenancy tc, ISecretProtectorSecurity secrets, OtpChallengeService challenges, OtpFactorService factors) : ICommandHandlerCqrs<ConfirmSmsCommandOtpFactors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ConfirmSmsCommandOtpFactors command, CancellationToken ct)
    {
        var challenge = await challenges.VerifyCodeAsync(command.Req.ChallengeId, command.Req.Code, OtpPurpose.Enrollment, ct);
        if (challenge is null || challenge.UserId != me.UserId || secrets.Unprotect(challenge.DestinationProtected) is not { } phone)
            return OutcomeCqrs.Problem(400, "invalid_code", "That code is not valid or has expired.");
        await factors.SetPhoneAsync(me.UserId, tc.Require().Id, phone, ct);
        return OutcomeCqrs.NoContent();
    }
}
