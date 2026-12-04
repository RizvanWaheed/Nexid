using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Internal.LdapConnectors;

/// <summary>POST <c>/internal/ldap/authenticate</c>: Authenticate against an LDAP connector.</summary>
public sealed record AuthenticateCommandLdapConnectors(LdapAuthenticateRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
