using Nexid.Auth;
using Nexid.Gateway.Context;
using Nexid.Gateway.Routing;

namespace Nexid.Tests.Gateway;

public sealed class ServiceRoutesTestsGateway
{
    [Fact]
    public void Every_route_targets_a_known_service_and_paths_are_unique()
    {
        Assert.All(ServiceRoutesRouting.Table, r => Assert.Contains(r.Service, ServiceNames.All.Concat(ServiceNames.Authorization)));
        Assert.Equal(ServiceRoutesRouting.Table.Count, ServiceRoutesRouting.Table.Select(r => r.Path).Distinct().Count());
        Assert.DoesNotContain(ServiceRoutesRouting.Table, r => r.Path.StartsWith("/internal", StringComparison.Ordinal));
    }

    [Fact]
    public void Specific_routes_win_over_catch_alls()
    {
        var password = ServiceRoutesRouting.Table.Single(r => r.Path.StartsWith("/api/admin/users/{userId}/password", StringComparison.Ordinal));
        var users = ServiceRoutesRouting.Table.Single(r => r.Path == "/api/admin/users/{**rest}");
        Assert.True(password.Order < users.Order);

        var roles = ServiceRoutesRouting.Table.Single(r => r.Path.StartsWith("/api/admin/apps/{appId}/roles", StringComparison.Ordinal));
        var apps = ServiceRoutesRouting.Table.Single(r => r.Path == "/api/admin/apps/{**rest}");
        Assert.True(roles.Order < apps.Order);
        Assert.Equal(ServiceNames.Directory, roles.Service);
        Assert.Equal(ServiceNames.AppRegistry, apps.Service);

        foreach (var (segment, service) in new[]
                 {
                     ("oauth", ServiceNames.OAuth), ("saml", ServiceNames.Saml), ("wsfed", ServiceNames.WsFederation),
                     ("ldap", ServiceNames.LdapServer), ("radius", ServiceNames.Radius),
                 })
        {
            var route = ServiceRoutesRouting.Table.Single(r => r.Path == $"/api/admin/apps/{{appId}}/{segment}/{{**rest}}");
            Assert.Equal(service, route.Service);
            Assert.True(route.Order < apps.Order);
        }
    }

    [Fact]
    public void Each_protocol_has_its_own_service()
    {
        string Owner(string path) => ServiceRoutesRouting.Table.Where(r => Matches(r.Path, path)).OrderBy(r => r.Order).First().Service;
        Assert.Equal(ServiceNames.Oidc, Owner("/connect/authorize"));
        Assert.Equal(ServiceNames.Oidc, Owner("/connect/userinfo"));
        Assert.Equal(ServiceNames.Oidc, Owner("/connect/endsession"));
        Assert.Equal(ServiceNames.Oidc, Owner("/.well-known/openid-configuration"));
        Assert.Equal(ServiceNames.OAuth, Owner("/connect/token"));
        Assert.Equal(ServiceNames.OAuth, Owner("/connect/introspect"));
        Assert.Equal(ServiceNames.OAuth, Owner("/connect/revoke"));
        Assert.Equal(ServiceNames.OAuth, Owner("/connect/device"));
        Assert.Equal(ServiceNames.Saml, Owner("/saml/acme/sso"));
        Assert.Equal(ServiceNames.WsFederation, Owner("/wsfed/acme"));
        Assert.Equal(ServiceNames.Kerberos, Owner("/api/auth/kerberos"));
        Assert.Equal(ServiceNames.Scim, Owner("/scim/v2/acme/Users"));
        Assert.Equal(ServiceNames.AppRegistry, Owner("/api/onboarding/reference-client"));
    }

    [Fact]
    public void Each_access_control_model_has_its_own_service()
    {
        string Owner(string path) => ServiceRoutesRouting.Table.Where(r => Matches(r.Path, path)).OrderBy(r => r.Order).First().Service;
        Assert.Equal(ServiceNames.AuthzDecision, Owner("/access/v1/evaluation"));
        Assert.Equal(ServiceNames.AuthzDecision, Owner("/.well-known/authzen-configuration"));
        Assert.Equal(ServiceNames.Oidc, Owner("/.well-known/jwks"));
        Assert.Equal(ServiceNames.AuthzDecision, Owner("/v1/decision/bindings"));
        Assert.Equal(ServiceNames.AuthzRbac, Owner("/v1/rbac/roles"));
        Assert.Equal(ServiceNames.AuthzGroups, Owner("/v1/groups/finance/members"));
        Assert.Equal(ServiceNames.AuthzAbac, Owner("/v1/abac/policies"));
        Assert.Equal(ServiceNames.AuthzRebac, Owner("/v1/rebac/check"));
        Assert.Equal(ServiceNames.AuthzRebac, Owner("/v1/rebac/tuples"));
    }

    /// <summary>Minimal route-template matcher for literal segments, {param} and a trailing {**catch-all}.</summary>
    private static bool Matches(string template, string path)
    {
        var t = template.Trim('/').Split('/');
        var p = path.Trim('/').Split('/');
        for (var i = 0; i < t.Length; i++)
        {
            if (t[i].StartsWith("{**", StringComparison.Ordinal)) return true;
            if (i >= p.Length) return false;
            if (t[i].StartsWith('{')) continue;
            if (!string.Equals(t[i], p[i], StringComparison.OrdinalIgnoreCase)) return false;
        }
        return t.Length == p.Length;
    }

    [Fact]
    public void Each_authentication_method_has_its_own_service()
    {
        string Owner(string prefix) => ServiceRoutesRouting.Table.Single(r => r.Path.StartsWith(prefix, StringComparison.Ordinal)).Service;
        Assert.Equal(ServiceNames.Password, Owner("/api/auth/password/"));
        Assert.Equal(ServiceNames.Totp, Owner("/api/auth/totp/"));
        Assert.Equal(ServiceNames.Passkey, Owner("/api/auth/passkey/"));
        Assert.Equal(ServiceNames.Federation, Owner("/api/auth/external/"));
        Assert.Equal(ServiceNames.Ldap, Owner("/api/admin/ldap/"));
        Assert.Equal(ServiceNames.Session, Owner("/api/session/"));
    }

    [Theory]
    [InlineData("acme.id.example.com", "id.example.com", "acme")]
    [InlineData("id.example.com", "id.example.com", null)]
    [InlineData("acme.evil.com", "id.example.com", null)]
    [InlineData("acme.id.example.com", null, null)]
    public void Tenant_from_subdomain(string host, string? baseDomain, string? expected) =>
        Assert.Equal(expected, TenantResolverContext.FromHost(host, baseDomain));
}
