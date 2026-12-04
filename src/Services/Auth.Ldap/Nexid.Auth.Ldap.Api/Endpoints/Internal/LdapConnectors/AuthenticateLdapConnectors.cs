using Nexid.Auth.Ldap.Application.Features.Internal.LdapConnectors;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Ldap.Api.Endpoints.Internal.LdapConnectors;

/// <summary>POST <c>/internal/ldap/authenticate</c>: Authenticate against an LDAP connector.</summary>
public sealed class AuthenticateLdapConnectors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/ldap");
        group.MapPost("/authenticate", (LdapAuthenticateRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new AuthenticateCommandLdapConnectors(req), ct).ToHttpResultAsync());
    }
}
