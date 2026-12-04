namespace Nexid.Protocols.Saml.Core;

public sealed record SamlEntitySpec(string EntityId, bool IsIdentityProvider, IReadOnlyList<SamlEndpointSpec> Endpoints, IReadOnlyList<SamlKeySpec> Keys,
    IReadOnlyList<string> NameIdFormats, bool AuthnRequestsSigned, bool WantAssertionsSigned);
