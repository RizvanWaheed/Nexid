namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>Either inline metadata XML or an HTTPS URL to fetch it from.</summary>
public sealed record MetadataImportInputContracts(string? Xml, string? Url);
