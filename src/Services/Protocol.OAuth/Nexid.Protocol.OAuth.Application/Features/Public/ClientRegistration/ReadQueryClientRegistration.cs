using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

/// <summary>GET <c>/connect/register/{clientId}</c>: Read a registered client (RFC 7592).</summary>
public sealed record ReadQueryClientRegistration(string ClientId, string? Bearer) : IQueryCqrs<RegistrationResultContracts>;
