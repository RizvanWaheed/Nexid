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

/// <summary>Handles <see cref="DisableEmailCommandOtpFactors"/> (DELETE <c>/api/account/otp/email</c>: Turn off e-mail codes.)</summary>
public sealed class DisableEmailCommandHandlerOtpFactors(ICurrentUserSecurity me, OtpFactorService factors) : ICommandHandlerCqrs<DisableEmailCommandOtpFactors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DisableEmailCommandOtpFactors command, CancellationToken ct)
    {
        await factors.RemoveAsync(me.UserId, OtpChannel.Email, "user", ct);
        return OutcomeCqrs.NoContent();
    }
}
