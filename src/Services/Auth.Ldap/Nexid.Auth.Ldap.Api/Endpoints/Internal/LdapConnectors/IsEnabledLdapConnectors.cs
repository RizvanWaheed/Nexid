using Nexid.Auth.Ldap.Application.Features.Internal.LdapConnectors;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Ldap.Api.Endpoints.Internal.LdapConnectors;

/// <summary>GET <c>/internal/ldap/enabled</c>: Is an LDAP connector enabled.</summary>
public sealed class IsEnabledLdapConnectors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/ldap");
        group.MapGet("/enabled", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new IsEnabledQueryLdapConnectors(), ct));
    }
}
