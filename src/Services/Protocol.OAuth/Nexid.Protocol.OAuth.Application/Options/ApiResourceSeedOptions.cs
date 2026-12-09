namespace Nexid.Protocol.OAuth.Application.Options;

/// <summary>One API resource from configuration (<c>Nexid:OAuth:Resources:n</c>).</summary>
public sealed class ApiResourceSeedOptions
{
    /// <summary>Absolute https URI (or URN) clients send as <c>resource=</c>, e.g. <c>https://mcp.example.com/mcp</c>.</summary>
    public string Identifier { get; set; } = "";

    public string Name { get; set; } = "";
    public string? Description { get; set; }

    /// <summary>Scopes the API accepts, e.g. <c>mcp:tools</c>.</summary>
    public List<string> Scopes { get; set; } = [];

    /// <summary>RFC 9728 metadata: documentation, policy and terms of service (https URLs).</summary>
    public string? DocumentationUrl { get; set; }
    public string? PolicyUrl { get; set; }
    public string? TermsUrl { get; set; }

    /// <summary>Self-registered clients (RFC 7591, client metadata documents) may request this API.</summary>
    public bool DynamicClients { get; set; }

    /// <summary>Organisation slugs that get this resource; empty: every organisation.</summary>
    public List<string> Tenants { get; set; } = [];
}
