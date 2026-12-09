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

/// <summary>Handles <see cref="EnableEmailCommandOtpFactors"/> (POST <c>/api/account/otp/email</c>: Turn on e-mail codes as a second factor.)</summary>
public sealed class EnableEmailCommandHandlerOtpFactors(ICurrentUserSecurity me, ITenantContextTenancy tc, IDirectoryClientClientContracts directory, OtpFactorService factors, OtpDeliveryService delivery) : ICommandHandlerCqrs<EnableEmailCommandOtpFactors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(EnableEmailCommandOtpFactors command, CancellationToken ct)
    {
        var tenant = tc.Require();
        if (!tenant.SignInMethods.EmailMfa || !delivery.EmailAvailable(tenant))
            return OutcomeCqrs.Problem(403, "method_not_allowed", "E-mail codes are not available for this organisation.");
        var user = await directory.GetUserAsync(me.UserId, ct) ?? throw new UnauthorizedExceptionDomain("Account not found.");
        if (user is not { EmailConfirmed: true, Email: not null })
            return OutcomeCqrs.Problem(400, "email_unconfirmed", "Confirm your e-mail address first.");
        await factors.EnableEmailAsync(me.UserId, tenant.Id, ct);
        return OutcomeCqrs.NoContent();
    }
}
