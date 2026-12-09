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

/// <summary>Handles <see cref="RespondCommandPushDevices"/> (POST <c>/api/auth/otp/push/challenges/{challengeId:guid}/respond</c>: Phone app: approve or deny a sign-in.)</summary>
public sealed class RespondCommandHandlerPushDevices(PushService push) : ICommandHandlerCqrs<RespondCommandPushDevices, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RespondCommandPushDevices command, CancellationToken ct)
    {
        await push.RespondAsync(command.ChallengeId, command.Req, ct);
        return OutcomeCqrs.NoContent();
    }
}
