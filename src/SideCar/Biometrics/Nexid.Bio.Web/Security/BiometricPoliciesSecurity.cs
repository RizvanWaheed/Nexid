namespace Nexid.Bio.Security;

/// <summary>Authorization policies of the biometric API (bearer tokens, scheme <see cref="BiometricApiAuthenticationSecurity.Scheme"/>).</summary>
public static class BiometricPoliciesSecurity
{
    public const string Read = "bio-api-read";
    public const string Enroll = "bio-api-enroll";
    public const string Verify = "bio-api-verify";
    public const string Identify = "bio-api-identify";
    public const string Admin = "bio-api-admin";
}
