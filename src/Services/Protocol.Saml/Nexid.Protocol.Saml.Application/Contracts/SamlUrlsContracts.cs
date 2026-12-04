namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>Per-tenant SAML endpoints. The IdP entity id is the metadata URL; the SP entity id is the SP metadata URL.</summary>
public sealed record SamlUrlsContracts(string IdpEntityId, string SsoUrl, string SloUrl, string SpEntityId, string AcsUrl)
{
    public static SamlUrlsContracts For(Uri origin, string tenantSlug)
    {
        var b = new Uri(origin, $"saml/{Uri.EscapeDataString(tenantSlug)}/").ToString();
        return new SamlUrlsContracts(b + "metadata", b + "sso", b + "slo", b + "sp/metadata", b + "sp/acs");
    }
}
