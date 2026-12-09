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

namespace Nexid.Auth.Otp.Application.Features.Public.OtpMfa;

/// <summary>Handles <see cref="SendCommandOtpMfa"/> (POST <c>/api/auth/otp/mfa/send</c>: Second factor: send an e-mail or SMS code.)</summary>
public sealed class SendCommandHandlerOtpMfa(ITenantContextTenancy tc, IPendingTokenServiceSecurity pending, IDirectoryClientClientContracts directory, IOtpDbContextAbstractions db, OtpFactorService factors, OtpChallengeService challenges, OtpDeliveryService delivery) : ICommandHandlerCqrs<SendCommandOtpMfa, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SendCommandOtpMfa command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        var p = await pending.RequireAsync(req.PendingToken, tc.TenantId);
        var sms = string.Equals(req.Channel, "sms", StringComparison.OrdinalIgnoreCase);
        if (sms ? !tenant.SignInMethods.SmsMfa : !tenant.SignInMethods.EmailMfa)
            return OutcomeCqrs.Problem(403, "method_not_allowed", "This verification method is not available.");
        var factor = await factors.FindAsync(p.UserId, sms ? OtpChannel.Sms : OtpChannel.Email, ct);
        if (factor is null) return OutcomeCqrs.Problem(400, "not_enrolled", "This verification method is not set up for your account.");
        var user = await directory.GetUserAsync(p.UserId, ct) ?? throw new UnauthorizedExceptionDomain("Unknown account.");

        var (challenge, code, _) = await challenges.IssueAsync(p.UserId, p.PendingId, sms ? OtpChannel.Sms : OtpChannel.Email, OtpPurpose.Mfa, false, null, null, null, ct);
        string destination;
        if (sms)
        {
            var phone = factors.PhoneOf(factor) ?? throw new DomainValidationExceptionDomain("The phone number is missing. Add it again in your security settings.");
            await delivery.SendSmsCodeAsync(phone, tenant, code, req.Locale ?? user.Locale, ct);
            destination = factor.DestinationHint ?? OtpCodeServices.MaskPhone(phone);
        }
        else
        {
            if (user is not { EmailConfirmed: true, Email: not null }) return OutcomeCqrs.Problem(400, "email_unconfirmed", "Your e-mail address is not confirmed.");
            await delivery.SendCodeEmailAsync(user, tenant, code, req.Locale, ct);
            destination = OtpCodeServices.MaskEmail(user.Email);
        }
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Ok(new MfaSendResponseContracts(challenge.Id, destination, challenges.ResendAfterSeconds));
    }
}
