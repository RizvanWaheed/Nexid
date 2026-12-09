using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

/// <summary>Handles <see cref="RegisterCommandClientRegistration"/> (POST <c>/connect/register</c>: Register a client (RFC 7591)).</summary>
public sealed class RegisterCommandHandlerClientRegistration(ClientRegistrationService registrations) : ICommandHandlerCqrs<RegisterCommandClientRegistration, RegistrationResultContracts>
{
    public async Task<RegistrationResultContracts> HandleAsync(RegisterCommandClientRegistration command, CancellationToken ct)
    {
        return await registrations.RegisterAsync(command.Request, command.Bearer, command.Ip, ct);
    }
}
