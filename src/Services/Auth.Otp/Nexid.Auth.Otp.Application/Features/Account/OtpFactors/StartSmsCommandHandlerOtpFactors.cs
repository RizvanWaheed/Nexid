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

/// <summary>Handles <see cref="StartSmsCommandOtpFactors"/> (POST <c>/api/account/otp/sms</c>: Add a phone number for SMS codes (sends a confirmation code).)</summary>
public sealed class StartSmsCommandHandlerOtpFactors(ICurrentUserSecurity me, ITenantContextTenancy tc, ISecretProtectorSecurity secrets, IOtpDbContextAbstractions db, OtpChallengeService challenges, OtpDeliveryService delivery) : ICommandHandlerCqrs<StartSmsCommandOtpFactors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(StartSmsCommandOtpFactors command, CancellationToken ct)
    {
        var tenant = tc.Require();
        if (!tenant.SignInMethods.SmsMfa || !delivery.SmsAvailable(tenant))
            return OutcomeCqrs.Problem(403, "method_not_allowed", "SMS codes are not available for this organisation.");
        var phone = PhoneNumberServices.Normalize(command.Req.Phone);
        if (phone is null) return OutcomeCqrs.Problem(400, "phone_invalid", "Enter the number in international format, e.g. +92 300 1234567.");
        if (!PhoneNumberServices.Allowed(tenant.SignInMethods.SmsCountryCodes, phone))
            return OutcomeCqrs.Problem(400, "phone_country_not_allowed", "SMS codes cannot be sent to this country.");
        var (challenge, code, _) = await challenges.IssueAsync(me.UserId, null, OtpChannel.Sms, OtpPurpose.Enrollment, false, null, secrets.Protect(phone), null, ct);
        await delivery.SendSmsCodeAsync(phone, tenant, code, command.Req.Locale, ct);
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Ok(new SmsStartResponseContracts(challenge.Id, OtpCodeServices.MaskPhone(phone), challenges.ResendAfterSeconds));
    }
}
