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

/// <summary>Handles <see cref="CreateActivationCommandOtpFactors"/> (POST <c>/api/account/otp/push/activations</c>: Create a code (QR) to register a phone for push approval.)</summary>
public sealed class CreateActivationCommandHandlerOtpFactors(ICurrentUserSecurity me, ITenantContextTenancy tc, PushService push) : ICommandHandlerCqrs<CreateActivationCommandOtpFactors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateActivationCommandOtpFactors command, CancellationToken ct)
    {
        return OutcomeCqrs.Ok(await push.CreateActivationAsync(me.UserId, tc.Require(), ct));
    }
}
