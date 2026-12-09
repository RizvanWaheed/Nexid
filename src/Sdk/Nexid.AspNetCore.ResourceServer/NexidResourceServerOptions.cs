namespace Nexid.AspNetCore.ResourceServer;

/// <summary>Configuration of an API protected by Nexid (section <c>Nexid:ResourceServer</c>).</summary>
public sealed class NexidResourceServerOptions
{
    public const string Section = "Nexid:ResourceServer";

    /// <summary>Nexid's issuer, e.g. <c>https://id.contoso.com</c>. Keys and discovery are fetched from it.</summary>
    public string Authority { get; set; } = "";

    /// <summary>
    /// This API's resource identifier (RFC 8707), exactly as registered in Admin → API resources, e.g.
    /// <c>https://mcp.contoso.com/mcp</c>. Tokens must carry it as their audience; it is also the public URL the metadata
    /// document is derived from.
    /// </summary>
    public string Resource { get; set; } = "";

    /// <summary>Scopes this API accepts (published as <c>scopes_supported</c>).</summary>
    public List<string> Scopes { get; set; } = [];

    /// <summary>RFC 9728 optional fields.</summary>
    public string? ResourceName { get; set; }
    public string? DocumentationUrl { get; set; }
    public string? PolicyUrl { get; set; }
    public string? TermsUrl { get; set; }

    /// <summary>
    /// The Nexid organisation (slug) the resource belongs to. When set, the metadata document is the one Nexid hosts for
    /// the resource (so changes made in the admin console reach clients without redeploying), cached for
    /// <see cref="MetadataCacheDuration"/>; the local settings above are the fallback when Nexid cannot be reached.
    /// </summary>
    public string? Organisation { get; set; }

    public TimeSpan MetadataCacheDuration { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>Only access tokens (<c>typ: at+jwt</c>, RFC 9068), never ID tokens. On by default.</summary>
    public bool AccessTokensOnly { get; set; } = true;

    /// <summary>Off only for a local Nexid over plain http.</summary>
    public bool RequireHttpsMetadata { get; set; } = true;
}
