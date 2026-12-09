namespace Nexid.Bio.Security;

/// <summary><c>Nexid:Biometrics:Api</c>: validation of Nexid access tokens presented to <c>/v1/biometrics/*</c>.</summary>
public sealed class BiometricApiOptionsSecurity
{
    public const string Section = "Nexid:Biometrics:Api";

    /// <summary>Nexid issuer (the public origin), e.g. <c>https://id.example.com</c>; defaults to <c>Nexid:PublicOrigin</c>.</summary>
    public string? Authority { get; set; }

    public string Audience { get; set; } = BiometricScopesSecurity.Resource;

    /// <summary>Where to fetch discovery and keys inside the cluster when the public authority is not reachable (e.g. <c>http://gateway:8080</c>).</summary>
    public string? BackchannelAddress { get; set; }

    public bool RequireHttpsMetadata { get; set; } = true;
}
