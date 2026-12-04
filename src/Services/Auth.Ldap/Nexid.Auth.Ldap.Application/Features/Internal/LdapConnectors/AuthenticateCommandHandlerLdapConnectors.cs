using Nexid.Auth.Ldap.Application.Services;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Internal.LdapConnectors;

/// <summary>Handles <see cref="AuthenticateCommandLdapConnectors"/> (POST <c>/internal/ldap/authenticate</c>: Authenticate against an LDAP connector).</summary>
public sealed class AuthenticateCommandHandlerLdapConnectors(LdapAuthenticationService auth) : ICommandHandlerCqrs<AuthenticateCommandLdapConnectors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(AuthenticateCommandLdapConnectors command, CancellationToken ct)
    {
        var req = command.Req;
        return await auth.AuthenticateAsync(req.Login, req.Password, ct) is { } assertion
                ? OutcomeCqrs.Ok(new AssertionResponseContracts(assertion))
                : OutcomeCqrs.Problem(401, "invalid_credentials", "The directory rejected the credentials.");
    }
}
