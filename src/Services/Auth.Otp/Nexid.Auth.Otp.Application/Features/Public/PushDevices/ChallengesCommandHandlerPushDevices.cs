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

/// <summary>Handles <see cref="ChallengesCommandPushDevices"/> (GET <c>/api/auth/otp/push/devices/{deviceId:guid}/challenges</c>: Phone app: pending approval requests (signed: <c>challenges\n{deviceId}\n{timestamp}</c>).)</summary>
public sealed class ChallengesCommandHandlerPushDevices(ITenantContextTenancy tc, PushService push) : ICommandHandlerCqrs<ChallengesCommandPushDevices, IReadOnlyList<DeviceChallengeViewContracts>>
{
    public async Task<IReadOnlyList<DeviceChallengeViewContracts>> HandleAsync(ChallengesCommandPushDevices command, CancellationToken ct)
    {
        return await push.PendingForDeviceAsync(command.DeviceId, command.Timestamp, command.Signature, tc.Require(), ct);
    }
}
