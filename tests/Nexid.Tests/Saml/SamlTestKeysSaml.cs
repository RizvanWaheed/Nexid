using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocols.Saml.Core;

namespace Nexid.Tests.Saml;

internal static class SamlTestKeysSaml
{
    private static readonly Lazy<SamlKeyMaterialContracts> IdpKey = new(() => Create("Test IdP"));
    private static readonly Lazy<SamlKeyMaterialContracts> SpKey = new(() => Create("Test SP"));

    public static SamlKeyMaterialContracts Idp => IdpKey.Value;
    public static SamlKeyMaterialContracts Sp => SpKey.Value;

    private static SamlKeyMaterialContracts Create(string subject)
    {
        var (cert, key, _) = SamlCertificates.CreateSelfSigned(subject, 1, DateTimeOffset.UtcNow);
        return new SamlKeyMaterialContracts(cert, key);
    }
}
