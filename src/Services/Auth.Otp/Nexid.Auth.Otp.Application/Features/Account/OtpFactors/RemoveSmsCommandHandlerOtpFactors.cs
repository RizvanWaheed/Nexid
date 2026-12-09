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

/// <summary>Handles <see cref="RemoveSmsCommandOtpFactors"/> (DELETE <c>/api/account/otp/sms</c>: Remove the phone number.)</summary>
public sealed class RemoveSmsCommandHandlerOtpFactors(ICurrentUserSecurity me, OtpFactorService factors) : ICommandHandlerCqrs<RemoveSmsCommandOtpFactors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RemoveSmsCommandOtpFactors command, CancellationToken ct)
    {
        await factors.RemoveAsync(me.UserId, OtpChannel.Sms, "user", ct);
        return OutcomeCqrs.NoContent();
    }
}
