namespace Nexid.Protocol.WsFederation.Application.Contracts;

/// <summary>Per-tenant STS: the passive endpoint doubles as issuer (entity id), metadata at the standard path.</summary>
public sealed record WsFedUrlsContracts(string Issuer, string PassiveEndpoint, string MetadataUrl)
{
    public static WsFedUrlsContracts For(Uri origin, string tenantSlug)
    {
        var endpoint = new Uri(origin, $"wsfed/{Uri.EscapeDataString(tenantSlug)}").ToString();
        return new WsFedUrlsContracts(endpoint, endpoint, endpoint + "/FederationMetadata/2007-06/FederationMetadata.xml");
    }
}
