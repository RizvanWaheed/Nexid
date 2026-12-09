using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

/// <summary>Handles <see cref="UpdateCommandClientRegistration"/> (PUT <c>/connect/register/{clientId}</c>: Update a registered client (RFC 7592)).</summary>
public sealed class UpdateCommandHandlerClientRegistration(ClientRegistrationService registrations) : ICommandHandlerCqrs<UpdateCommandClientRegistration, RegistrationResultContracts>
{
    public async Task<RegistrationResultContracts> HandleAsync(UpdateCommandClientRegistration command, CancellationToken ct)
    {
        return await registrations.UpdateAsync(command.ClientId, command.Bearer, command.Request, ct);
    }
}
