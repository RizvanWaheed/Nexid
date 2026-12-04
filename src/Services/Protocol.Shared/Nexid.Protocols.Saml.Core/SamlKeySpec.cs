namespace Nexid.Protocols.Saml.Core;

/// <summary>A KeyDescriptor: <c>use</c> is "signing", "encryption" or null (both).</summary>
public sealed record SamlKeySpec(string? Use, string CertificateBase64);
