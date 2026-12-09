using Nexid.Auth;
using Nexid.Bio.Domain;
using Nexid.Common.Deployment;
using Nexid.Gateway.Routing;
using Nexid.Gateway.Security;

namespace Nexid.Tests.Gateway;

/// <summary>
/// Biometric routing: every modality signs users in through its own service, the biometric service keeps the policy and
/// self-service enrollment, and the gateway's path segment for a modality is exactly the slug its service mounts.
/// </summary>
public sealed class BiometricRoutesTestsGateway
{
    private static string Owner(string path) =>
        ServiceRoutesRouting.Table.Where(r => Matches(r.Path, path)).OrderBy(r => r.Order).First().Service;

    [Fact]
    public void Each_modality_signs_users_in_through_its_own_service()
    {
        foreach (var route in ModalityRoutesDomain.All)
        {
            foreach (var flow in new[] { "sign-in", "mfa", "identify" })
                Assert.Equal(route.ServiceName, Owner($"/api/auth/biometric/{route.Slug}/{flow}"));
            Assert.Equal(route.ServiceName, Owner($"/v1/biometrics/{route.Slug}/verifications"));
            Assert.Equal(route.ServiceName, Owner($"/api/admin/biometrics/{route.Slug}/templates"));
        }
    }

    [Fact]
    public void The_gateway_segment_of_each_modality_is_its_slug()
    {
        Assert.Equal(ServiceNames.BioModalities.Order(), ModalityRoutesDomain.All.Select(r => r.ServiceName).Order());
        Assert.All(ModalityRoutesDomain.All, r => Assert.Equal("bio-" + r.Slug, r.ServiceName));
    }

    [Fact]
    public void The_biometric_service_keeps_the_policy_and_self_service()
    {
        Assert.Equal(ServiceNames.Biometric, Owner("/api/auth/biometric/options"));
        Assert.Equal(ServiceNames.Biometric, Owner("/api/account/biometrics/face"));
        Assert.Equal(ServiceNames.Biometric, Owner("/api/admin/biometrics/policy"));
        Assert.Equal(ServiceNames.BioSubjects, Owner("/api/admin/biometrics/subjects/123"));
        Assert.Equal(ServiceNames.BioSubjects, Owner("/v1/biometrics/subjects/lookup"));
        Assert.Equal(ServiceNames.BioSubjects, Owner("/v1/biometrics/modalities"));
    }

    [Fact]
    public void Sign_in_routes_are_rate_limited_as_authentication()
    {
        Assert.All(ServiceRoutesRouting.Table.Where(r => r.Path.StartsWith("/api/auth/biometric/", StringComparison.Ordinal)),
            r => Assert.Equal(RateLimitPoliciesSecurity.Auth, r.RateLimit));
    }

    [Fact]
    public void Without_the_biometric_module_no_biometric_route_is_served()
    {
        var routes = ServiceRoutesRouting.BuildRoutes(DeployedModulesDeployment.Parse("totp"));
        Assert.DoesNotContain(routes, r => r.ClusterId is not null && (r.ClusterId == ServiceNames.Biometric || r.ClusterId.StartsWith("bio-", StringComparison.Ordinal)));
    }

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
}
