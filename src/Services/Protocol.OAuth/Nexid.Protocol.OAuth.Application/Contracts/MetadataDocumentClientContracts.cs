namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>Internal: make sure the client identified by a metadata document URL exists (authorize, OIDC service).</summary>
public sealed record MetadataDocumentClientContracts(string ClientId, Guid? TenantId);
