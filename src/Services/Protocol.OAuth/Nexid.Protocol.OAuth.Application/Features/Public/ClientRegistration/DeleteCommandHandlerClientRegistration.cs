using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

/// <summary>Handles <see cref="DeleteCommandClientRegistration"/> (DELETE <c>/connect/register/{clientId}</c>: Delete a registered client (RFC 7592)).</summary>
public sealed class DeleteCommandHandlerClientRegistration(ClientRegistrationService registrations) : ICommandHandlerCqrs<DeleteCommandClientRegistration, RegistrationResultContracts>
{
    public async Task<RegistrationResultContracts> HandleAsync(DeleteCommandClientRegistration command, CancellationToken ct)
    {
        return await registrations.DeleteAsync(command.ClientId, command.Bearer, ct);
    }
}
