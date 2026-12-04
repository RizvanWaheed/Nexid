namespace Nexid.Protocols.Saml.Core;

public sealed record Saml2AttributeSpec(string Name, string NameFormat, string? FriendlyName, IReadOnlyList<string> Values);
