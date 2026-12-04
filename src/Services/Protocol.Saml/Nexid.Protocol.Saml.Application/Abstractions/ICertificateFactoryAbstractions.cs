namespace Nexid.Protocol.Saml.Application.Abstractions;

public interface ICertificateFactoryAbstractions
{
    (string CertificatePem, string PrivateKeyPem, DateTimeOffset NotAfter) CreateSigningCertificate(string subject);
    /// <summary>Normalises PEM/base64 input to PEM and checks it parses. Throws DomainValidationException.</summary>
    string Normalize(string certificate);
    string Thumbprint(string certificatePem);
    DateTimeOffset NotAfter(string certificatePem);
}
