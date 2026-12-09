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

/// <summary>Handles <see cref="GetStatusQueryOtpFactors"/> (GET <c>/api/account/otp</c>: The user's e-mail, SMS and push second factors.)</summary>
public sealed class GetStatusQueryHandlerOtpFactors(ICurrentUserSecurity me, ITenantContextTenancy tc, IDirectoryClientClientContracts directory, OtpFactorService factors, OtpDeliveryService delivery, PushService push) : IQueryHandlerCqrs<GetStatusQueryOtpFactors, OtpStatusViewContracts>
{
    public async Task<OtpStatusViewContracts> HandleAsync(GetStatusQueryOtpFactors query, CancellationToken ct)
    {
        var tenant = tc.Require();
        var policy = tenant.SignInMethods;
        var user = await directory.GetUserAsync(me.UserId, ct) ?? throw new UnauthorizedExceptionDomain("Account not found.");
        var email = await factors.FindAsync(me.UserId, OtpChannel.Email, ct);
        var sms = await factors.FindAsync(me.UserId, OtpChannel.Sms, ct);
        return new OtpStatusViewContracts(
            new EmailFactorViewContracts(policy.EmailMfa && delivery.EmailAvailable(tenant), email is not null, user.Email, user.EmailConfirmed),
            new SmsFactorViewContracts(policy.SmsMfa && delivery.SmsAvailable(tenant), sms is not null, sms?.DestinationHint, policy.SmsCountryCodes),
            new PushFactorViewContracts(policy.PushMfa && push.Available(tenant), await push.DevicesAsync(me.UserId, ct)));
    }
}
