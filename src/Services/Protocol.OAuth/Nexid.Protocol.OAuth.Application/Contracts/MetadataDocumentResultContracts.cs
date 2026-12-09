namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>Whether the metadata-document client can be used; otherwise an OAuth error and its description.</summary>
public sealed record MetadataDocumentResultContracts(bool Ok, string? Error = null, string? Description = null);
