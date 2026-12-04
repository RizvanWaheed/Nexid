namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>Decrypted signing key of a tenant, for the duration of one request.</summary>
public sealed record SamlKeyMaterialContracts(string CertificatePem, string PrivateKeyPem);
