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

namespace Nexid.Auth.Otp.Application.Features.Public.PushDevices;

/// <summary>Handles <see cref="UpdateTokenCommandPushDevices"/> (PUT <c>/api/auth/otp/push/devices/{deviceId:guid}/token</c>: Phone app: replace its push token.)</summary>
public sealed class UpdateTokenCommandHandlerPushDevices(PushService push) : ICommandHandlerCqrs<UpdateTokenCommandPushDevices, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateTokenCommandPushDevices command, CancellationToken ct)
    {
        await push.UpdateTokenAsync(command.DeviceId, command.Req, ct);
        return OutcomeCqrs.NoContent();
    }
}
