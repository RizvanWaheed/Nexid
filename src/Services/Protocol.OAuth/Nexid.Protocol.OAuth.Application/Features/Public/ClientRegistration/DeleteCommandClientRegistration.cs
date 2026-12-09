using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

/// <summary>DELETE <c>/connect/register/{clientId}</c>: Delete a registered client (RFC 7592).</summary>
public sealed record DeleteCommandClientRegistration(string ClientId, string? Bearer) : ICommandCqrs<RegistrationResultContracts>;
