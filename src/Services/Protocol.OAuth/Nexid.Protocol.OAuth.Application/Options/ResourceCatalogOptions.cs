namespace Nexid.Protocol.OAuth.Application.Options;

/// <summary>
/// <c>Nexid:OAuth</c>: API resources (RFC 8707) defined by the installation. They appear in every organisation's
/// Admin → API resources (or only in the organisations listed in <c>Tenants</c>), read-only, next to the ones the
/// organisation adds itself — for APIs shared by all organisations, such as a hosted MCP server.
/// </summary>
public sealed class ResourceCatalogOptions
{
    public const string Section = "Nexid:OAuth";

    public List<ApiResourceSeedOptions> Resources { get; set; } = [];
}
