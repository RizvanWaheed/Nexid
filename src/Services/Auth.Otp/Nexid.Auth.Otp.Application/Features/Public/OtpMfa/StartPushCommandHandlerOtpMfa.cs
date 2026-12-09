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

/// <summary>Handles <see cref="StartPushCommandOtpMfa"/> (POST <c>/api/auth/otp/mfa/push/start</c>: Second factor: ask the registered phones for approval.)</summary>
public sealed class StartPushCommandHandlerOtpMfa(ITenantContextTenancy tc, IPendingTokenServiceSecurity pending, PushService push) : ICommandHandlerCqrs<StartPushCommandOtpMfa, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(StartPushCommandOtpMfa command, CancellationToken ct)
    {
        var p = await pending.RequireAsync(command.Req.PendingToken, tc.TenantId);
        return OutcomeCqrs.Ok(await push.StartAsync(p, tc.Require(), ct));
    }
}
