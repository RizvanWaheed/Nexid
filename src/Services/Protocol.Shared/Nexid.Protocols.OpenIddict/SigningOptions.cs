namespace Nexid.Protocols.OpenIddict;

/// <summary>Token signing/encryption certificates (PKCS#12), identical on every OIDC and OAuth replica. Required outside Development.</summary>
public sealed class SigningOptions
{
    public const string Section = "Nexid:Signing";

    public string? SigningCertificatePath { get; set; }
    public string? SigningCertificatePassword { get; set; }
    public string? EncryptionCertificatePath { get; set; }
    public string? EncryptionCertificatePassword { get; set; }
}
