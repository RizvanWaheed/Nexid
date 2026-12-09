using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

/// <summary>PUT <c>/connect/register/{clientId}</c>: Update a registered client (RFC 7592).</summary>
public sealed record UpdateCommandClientRegistration(string ClientId, string? Bearer, ClientRegistrationRequestContracts Request) : ICommandCqrs<RegistrationResultContracts>;
