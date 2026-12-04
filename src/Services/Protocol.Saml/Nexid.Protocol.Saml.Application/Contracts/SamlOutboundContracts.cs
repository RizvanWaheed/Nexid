namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>An outbound message: a redirect URL, or an auto-posted form to <see cref="Url"/>.</summary>
public sealed record SamlOutboundContracts(bool IsPost, string Url, IReadOnlyDictionary<string, string> Fields)
{
    public static SamlOutboundContracts Redirect(string url) => new(false, url, new Dictionary<string, string>());
}
