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

/// <summary>Handles <see cref="RemoveDeviceCommandOtpFactors"/> (DELETE <c>/api/account/otp/push/devices/{deviceId:guid}</c>: Remove a phone registered for push approval.)</summary>
public sealed class RemoveDeviceCommandHandlerOtpFactors(ICurrentUserSecurity me, PushService push) : ICommandHandlerCqrs<RemoveDeviceCommandOtpFactors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RemoveDeviceCommandOtpFactors command, CancellationToken ct)
    {
        await push.RemoveDeviceAsync(me.UserId, command.DeviceId, ct);
        return OutcomeCqrs.NoContent();
    }
}
