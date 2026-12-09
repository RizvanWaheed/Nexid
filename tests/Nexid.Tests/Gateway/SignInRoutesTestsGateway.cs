using Nexid.Auth;
using Nexid.Gateway.Routing;

namespace Nexid.Tests.Gateway;

/// <summary>
/// Paths added for one-time codes, push approval, consent, home-realm discovery and data residency reach the service that
/// mounts them (a wrong owner is a 404 in production).
/// </summary>
public sealed class SignInRoutesTestsGateway
{
    [Theory]
    [InlineData("/api/auth/otp/email/start", ServiceNames.Otp)]
    [InlineData("/api/auth/otp/link/redeem", ServiceNames.Otp)]
    [InlineData("/api/auth/otp/mfa/send", ServiceNames.Otp)]
    [InlineData("/api/auth/otp/mfa/push/status", ServiceNames.Otp)]
    [InlineData("/api/auth/otp/push/devices/activate", ServiceNames.Otp)]
    [InlineData("/api/account/otp", ServiceNames.Otp)]
    [InlineData("/api/account/otp/sms/confirm", ServiceNames.Otp)]
    [InlineData("/api/auth/consent", ServiceNames.Oidc)]
    [InlineData("/api/account/connected-apps", ServiceNames.Oidc)]
    [InlineData("/api/account/connected-apps/my-client", ServiceNames.Oidc)]
    [InlineData("/api/auth/discover", ServiceNames.Tenant)]
    [InlineData("/api/onboarding/regions", ServiceNames.Tenant)]
    [InlineData("/api/admin/tenant/domains", ServiceNames.Tenant)]
    [InlineData("/api/admin/tenant/domains/0198c7e0-0000-7000-8000-000000000000/verify", ServiceNames.Tenant)]
    [InlineData("/api/admin/tenant/sign-in-methods", ServiceNames.Tenant)]
    [InlineData("/api/admin/tenant/residency", ServiceNames.Tenant)]
    [InlineData("/api/admin/privacy/purposes", ServiceNames.Privacy)]
    [InlineData("/api/admin/privacy/consents/summary", ServiceNames.Privacy)]
    [InlineData("/api/account/privacy/consents/pending", ServiceNames.Privacy)]
    [InlineData("/api/admin/api-resources", ServiceNames.OAuth)]
    [InlineData("/.well-known/oauth-protected-resource/v1", ServiceNames.OAuth)]
    [InlineData("/.well-known/oauth-protected-resource/v1/biometrics", ServiceNames.OAuth)]
    [InlineData("/api/oauth/protected-resources/acme", ServiceNames.OAuth)]
    [InlineData("/connect/register", ServiceNames.OAuth)]
    [InlineData("/connect/ciba", ServiceNames.OAuth)]
    [InlineData("/api/account/agent-approvals", ServiceNames.OAuth)]
    [InlineData("/api/account/agent-approvals/user-code", ServiceNames.OAuth)]
    [InlineData("/api/account/approvals", ServiceNames.Governance)]
    [InlineData("/api/admin/oauth/ciba", ServiceNames.OAuth)]
    [InlineData("/connect/register/dyn_abc", ServiceNames.OAuth)]
    [InlineData("/api/admin/oauth/registration", ServiceNames.OAuth)]
    [InlineData("/api/admin/oauth/registration/tokens", ServiceNames.OAuth)]
    [InlineData("/.well-known/oauth-authorization-server", ServiceNames.Oidc)]
    [InlineData("/.well-known/openid-configuration", ServiceNames.Oidc)]
    [InlineData("/api/admin/api-resources/0198c7e0-0000-7000-8000-000000000000", ServiceNames.OAuth)]
    public void New_paths_reach_their_service(string path, string service) => Assert.Equal(service, Owner(path));

    [Fact]
    public void Otp_is_a_deployable_sign_in_module() => Assert.Contains(ServiceNames.Otp, ServiceNames.All);

    private static string Owner(string path) =>
        ServiceRoutesRouting.Table.Where(r => Matches(r.Path, path)).OrderBy(r => r.Order).First().Service;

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
