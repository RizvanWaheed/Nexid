namespace Nexid.Protocol.Saml.Domain;

public sealed record AcsEndpoint(string Url, int Index, bool IsDefault, SamlBindingType Binding);
