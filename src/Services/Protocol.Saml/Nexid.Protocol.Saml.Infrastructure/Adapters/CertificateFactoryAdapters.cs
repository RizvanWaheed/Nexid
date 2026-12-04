using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocols.Saml.Core;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Infrastructure.Adapters;

public sealed class CertificateFactoryAdapters(TimeProvider time) : ICertificateFactoryAbstractions
{
    public (string CertificatePem, string PrivateKeyPem, DateTimeOffset NotAfter) CreateSigningCertificate(string subject) =>
        SamlCertificates.CreateSelfSigned(subject, years: 3, time.GetUtcNow());

    public string Normalize(string certificate)
    {
        try
        {
            return SamlCertificates.ToPem(certificate);
        }
        catch (Exception ex) when (ex is SamlFormatException or FormatException or System.Security.Cryptography.CryptographicException)
        {
            throw new DomainValidationExceptionDomain("A certificate is not a valid X.509 certificate (PEM or base64 DER).");
        }
    }

    public string Thumbprint(string certificatePem) => SamlCertificates.Thumbprint(certificatePem);
    public DateTimeOffset NotAfter(string certificatePem) => SamlCertificates.NotAfter(certificatePem);
}
