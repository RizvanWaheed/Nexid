using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>Handles <see cref="RevokeTokenCommandClientRegistration"/> (DELETE <c>/api/admin/oauth/registration/tokens/{id:guid}</c>: Revoke an initial access token).</summary>
public sealed class RevokeTokenCommandHandlerClientRegistration(ClientRegistrationService registrations) : ICommandHandlerCqrs<RevokeTokenCommandClientRegistration, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RevokeTokenCommandClientRegistration command, CancellationToken ct)
    {
        await registrations.RevokeTokenAsync(command.Id, ct);
        return OutcomeCqrs.NoContent();
    }
}
