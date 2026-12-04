namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record CertificateViewContracts(string Thumbprint, DateTimeOffset NotAfter, bool Active, string Pem);
