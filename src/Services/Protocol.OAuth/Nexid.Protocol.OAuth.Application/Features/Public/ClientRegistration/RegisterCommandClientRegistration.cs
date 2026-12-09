using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

/// <summary>POST <c>/connect/register</c>: Register a client (RFC 7591).</summary>
public sealed record RegisterCommandClientRegistration(ClientRegistrationRequestContracts Request, string? Bearer, string? Ip) : ICommandCqrs<RegistrationResultContracts>;
