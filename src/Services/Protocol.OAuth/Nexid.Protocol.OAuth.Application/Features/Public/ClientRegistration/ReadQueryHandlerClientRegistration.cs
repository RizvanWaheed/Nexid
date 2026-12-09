using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

/// <summary>Handles <see cref="ReadQueryClientRegistration"/> (GET <c>/connect/register/{clientId}</c>: Read a registered client (RFC 7592)).</summary>
public sealed class ReadQueryHandlerClientRegistration(ClientRegistrationService registrations) : IQueryHandlerCqrs<ReadQueryClientRegistration, RegistrationResultContracts>
{
    public async Task<RegistrationResultContracts> HandleAsync(ReadQueryClientRegistration query, CancellationToken ct)
    {
        return await registrations.ReadAsync(query.ClientId, query.Bearer, ct);
    }
}
