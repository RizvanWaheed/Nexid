using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>
/// An API that access tokens can be issued for (RFC 8707 resource indicator), such as an MCP server or a company API.
/// Clients name it with <c>resource=</c> and get a token whose only audience is its <see cref="Identifier"/>, carrying only
/// the <see cref="Scopes"/> it accepts. Applications must be granted the resource before they can ask for it.
/// </summary>
public sealed class ApiResource : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }

    /// <summary>Canonical identifier (<see cref="ResourceIndicatorDomain.Normalize"/>), e.g. <c>https://mcp.contoso.com/mcp</c>.</summary>
    public required string Identifier { get; set; }

    public required string Name { get; set; }
    public string? Description { get; set; }

    /// <summary>Scopes this API accepts (e.g. <c>mcp:tools</c>, <c>orders.read</c>); a token for it carries only these.</summary>
    public List<string> Scopes { get; set; } = [];

    /// <summary>RFC 9728 <c>resource_documentation</c>, <c>resource_policy_uri</c>, <c>resource_tos_uri</c> (https).</summary>
    public string? DocumentationUrl { get; set; }
    public string? PolicyUrl { get; set; }
    public string? TermsUrl { get; set; }

    /// <summary>Self-registered clients (RFC 7591, CIMD) may request this API. Off by default.</summary>
    public bool DynamicClients { get; set; }

    /// <summary>Disabled resources cannot be requested; existing tokens stay valid until they expire.</summary>
    public bool Enabled { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
