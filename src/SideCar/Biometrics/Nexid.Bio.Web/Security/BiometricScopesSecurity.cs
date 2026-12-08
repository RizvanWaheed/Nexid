namespace Nexid.Bio.Security;

/// <summary>
/// OAuth scopes of the biometric API. Access tokens granted any of them carry the audience <see cref="Resource"/>
/// (registered by the OAuth service). <c>biometrics.admin</c> includes every other scope.
/// </summary>
public static class BiometricScopesSecurity
{
    public const string Resource = "nexid-biometrics";
    public const string Read = "biometrics.read";
    public const string Enroll = "biometrics.enroll";
    public const string Verify = "biometrics.verify";
    public const string Identify = "biometrics.identify";
    public const string Admin = "biometrics.admin";

    public static readonly IReadOnlyList<string> All = [Read, Enroll, Verify, Identify, Admin];
}
