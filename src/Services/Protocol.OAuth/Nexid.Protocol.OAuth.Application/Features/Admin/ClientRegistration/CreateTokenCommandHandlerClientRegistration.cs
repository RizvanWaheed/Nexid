using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>Handles <see cref="CreateTokenCommandClientRegistration"/> (POST <c>/api/admin/oauth/registration/tokens</c>: Create an initial access token (shown once)).</summary>
public sealed class CreateTokenCommandHandlerClientRegistration(ClientRegistrationService registrations) : ICommandHandlerCqrs<CreateTokenCommandClientRegistration, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateTokenCommandClientRegistration command, CancellationToken ct)
    {
        var created = await registrations.CreateTokenAsync(command.Input, ct);
        return OutcomeCqrs.Created($"/api/admin/oauth/registration/tokens/{created.Token.Id}", created);
    }
}
