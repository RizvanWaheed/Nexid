using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace Nexid.Protocols.Saml.Core;

public static partial class SamlCertificates
{
    /// <summary>Self-signed RSA-3072 signing certificate, as SAML/WS-Fed metadata expects (trust is by pinning, not by chain).</summary>
    public static (string CertificatePem, string PrivateKeyPem, DateTimeOffset NotAfter) CreateSelfSigned(string subject, int years, DateTimeOffset now)
    {
        using var rsa = RSA.Create(3072);
        var request = new CertificateRequest(new X500DistinguishedName($"CN={subject}"), rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: true));
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        using var cert = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(years));
        return (cert.ExportCertificatePem(), rsa.ExportPkcs8PrivateKeyPem(), cert.NotAfter.ToUniversalTime());
    }

    public static X509Certificate2 WithKey(string certificatePem, string privateKeyPem) => X509Certificate2.CreateFromPem(certificatePem, privateKeyPem);

    /// <summary>Accepts PEM or bare base64 DER (as found in metadata ds:X509Certificate).</summary>
    public static X509Certificate2 Public(string pemOrBase64)
    {
        try
        {
            return X509CertificateLoader.LoadCertificate(Convert.FromBase64String(Base64Body(pemOrBase64)));
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new SamlFormatException("Invalid X.509 certificate.", ex);
        }
    }

    public static IReadOnlyList<X509Certificate2> Public(IEnumerable<string> certificates) => certificates.Select(Public).ToList();

    public static string Base64Body(string pemOrBase64) => Whitespace().Replace(PemArmor().Replace(pemOrBase64, ""), "");

    public static string ToPem(string base64) => X509CertificateLoader.LoadCertificate(Convert.FromBase64String(Base64Body(base64))).ExportCertificatePem();

    public static string Thumbprint(string pemOrBase64)
    {
        using var cert = Public(pemOrBase64);
        return cert.GetCertHashString(HashAlgorithmName.SHA256);
    }

    public static DateTimeOffset NotAfter(string pemOrBase64)
    {
        using var cert = Public(pemOrBase64);
        return cert.NotAfter.ToUniversalTime();
    }

    [GeneratedRegex(@"-----(BEGIN|END) CERTIFICATE-----")]
    private static partial Regex PemArmor();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
