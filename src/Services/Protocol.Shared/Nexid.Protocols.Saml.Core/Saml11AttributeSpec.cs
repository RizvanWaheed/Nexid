namespace Nexid.Protocols.Saml.Core;

/// <summary>SAML 1.1 attribute: claim URI split into AttributeNamespace + AttributeName (as WIF/ADFS do).</summary>
public sealed record Saml11AttributeSpec(string ClaimType, IReadOnlyList<string> Values);
