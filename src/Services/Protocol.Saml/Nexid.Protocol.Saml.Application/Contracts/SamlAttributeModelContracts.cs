namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SamlAttributeModelContracts(string Name, string NameFormat, string? FriendlyName, IReadOnlyList<string> Values);
