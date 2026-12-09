using Nexid.Auth.SharedKernel;
using Nexid.Auth.Hosting;
using Nexid.AppRegistry.Domain;

namespace Nexid.Tests.AppRegistry;

public sealed class LoginMethodPolicyTestsAppRegistry
{
    [Theory]
    [InlineData(new[] { "pwd" }, LoginMethodsDomain.Password, true)]
    [InlineData(new[] { "pwd", "otp", "mfa" }, LoginMethodsDomain.Passkey, false)]
    [InlineData(new[] { "hwk", "mfa" }, LoginMethodsDomain.Passkey, true)]
    [InlineData(new[] { "bio", "face" }, LoginMethodsDomain.Biometric, true)]
    [InlineData(new[] { "bio", "face" }, LoginMethodsDomain.Password, false)]
    [InlineData(new[] { "pwd", "bio", "iris", "mfa" }, LoginMethodsDomain.Password, true)]   // biometric second factor: a password sign-in
    [InlineData(new[] { "pwd", "bio", "iris", "mfa" }, LoginMethodsDomain.Biometric, false)]
    [InlineData(new[] { "fed", "social" }, LoginMethodsDomain.Password | LoginMethodsDomain.Social, true)]
    [InlineData(new[] { "fed", "enterprise" }, LoginMethodsDomain.Social, false)]
    [InlineData(new[] { "pwd", "ldap" }, LoginMethodsDomain.Ldap, true)]
    [InlineData(new[] { "email" }, LoginMethodsDomain.EmailLink, true)]                       // magic link
    [InlineData(new[] { "otp", "email" }, LoginMethodsDomain.EmailLink, true)]                // e-mail sign-in code
    [InlineData(new[] { "otp", "email" }, LoginMethodsDomain.Password, false)]
    [InlineData(new[] { "pwd", "otp", "email", "mfa" }, LoginMethodsDomain.Password, true)]   // e-mail code as a second factor
    [InlineData(new[] { "pwd", "otp", "email", "mfa" }, LoginMethodsDomain.EmailLink, false)]
    [InlineData(new[] { "pwd", "swk", "push", "mfa" }, LoginMethodsDomain.Password, true)]
    [InlineData(new[] { "email", "bio", "face", "mfa" }, LoginMethodsDomain.EmailLink, true)] // link first, face second
    [InlineData(new[] { "bio", "face", "otp", "email", "mfa" }, LoginMethodsDomain.Biometric, true)]
    [InlineData(new[] { "bio", "face", "otp", "email", "mfa" }, LoginMethodsDomain.EmailLink, false)]
    public void Login_method_allow_list(string[] amr, LoginMethodsDomain allowed, bool expected) =>
        Assert.Equal(expected, LoginMethodPolicy.IsAllowed(amr, allowed));

    [Theory]
    [InlineData("mfa", true)]
    [InlineData("urn:nexid:mfa something", true)]
    [InlineData("silver", false)]
    [InlineData(null, false)]
    public void Acr_values_request_mfa(string? acr, bool expected) =>
        Assert.Equal(expected, LoginMethodPolicy.RequestsMfa(acr));

    [Theory]
    [InlineData("/admin", "/admin")]
    [InlineData("//evil.com", "/account")]
    [InlineData("/\\evil.com", "/account")]
    [InlineData("https://evil.com", "/account")]
    public void Return_urls_must_be_local(string input, string expected) =>
        Assert.Equal(expected, ApiResultsHosting.SafeReturnUrl(input));
}
