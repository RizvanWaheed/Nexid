using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>Handles <see cref="UpdatePolicyCommandClientRegistration"/> (PUT <c>/api/admin/oauth/registration</c>: Update the client registration rules).</summary>
public sealed class UpdatePolicyCommandHandlerClientRegistration(ClientRegistrationService registrations) : ICommandHandlerCqrs<UpdatePolicyCommandClientRegistration, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdatePolicyCommandClientRegistration command, CancellationToken ct)
    {
        return OutcomeCqrs.Ok(await registrations.UpdatePolicyAsync(command.Input, ct));
    }
}
