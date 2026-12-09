namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>
/// An API resource with where it comes from (<c>admin</c>; <c>configuration</c> and <c>nexid</c> are read-only), how
/// many applications may request it, and where its RFC 9728 metadata is hosted by Nexid.
/// </summary>
public sealed record ApiResourceViewContracts(Guid? Id, string Identifier, string Name, string? Description, IReadOnlyList<string> Scopes, bool Enabled,
    string Source, int Applications, string? DocumentationUrl = null, string? PolicyUrl = null, string? TermsUrl = null, string? MetadataUrl = null,
    bool DynamicClients = false);
