using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.Ciba;

/// <summary>Handles <see cref="UpdatePolicyCommandCiba"/> (PUT <c>/api/admin/oauth/ciba</c>: Update the backchannel authentication (CIBA) rules).</summary>
public sealed class UpdatePolicyCommandHandlerCiba(CibaService ciba) : ICommandHandlerCqrs<UpdatePolicyCommandCiba, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdatePolicyCommandCiba command, CancellationToken ct)
    {
        return OutcomeCqrs.Ok(await ciba.UpdatePolicyAsync(command.Input, ct));
    }
}
