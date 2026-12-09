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

/// <summary>Handles <see cref="ActivateCommandPushDevices"/> (POST <c>/api/auth/otp/push/devices/activate</c>: Phone app: register with an activation code.)</summary>
public sealed class ActivateCommandHandlerPushDevices(ITenantContextTenancy tc, PushService push, IDirectoryClientClientContracts directory) : ICommandHandlerCqrs<ActivateCommandPushDevices, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ActivateCommandPushDevices command, CancellationToken ct)
    {
        var tenant = tc.Require();
        var device = await push.ActivateAsync(command.Req, tenant, ct);
        var user = await directory.GetUserAsync(device.UserId, ct);
        return OutcomeCqrs.Created($"/api/auth/otp/push/devices/{device.Id}", new DeviceActivateResponseContracts(device.Id, tenant.Slug, user?.UserName ?? string.Empty));
    }
}
