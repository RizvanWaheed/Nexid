using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>Handles <see cref="DeleteClientCommandClientRegistration"/> (DELETE <c>/api/admin/oauth/registration/clients/{applicationId:guid}</c>: Delete a self-registered client).</summary>
public sealed class DeleteClientCommandHandlerClientRegistration(ClientRegistrationService registrations) : ICommandHandlerCqrs<DeleteClientCommandClientRegistration, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteClientCommandClientRegistration command, CancellationToken ct)
    {
        await registrations.DeleteClientAsync(command.ApplicationId, ct);
        return OutcomeCqrs.NoContent();
    }
}
