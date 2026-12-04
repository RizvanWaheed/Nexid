namespace Nexid.Protocol.WsFederation.Domain;

/// <summary>SAML 1.1 is what SharePoint, WIF and most ADFS-era RPs expect; SAML 2.0 for newer middleware.</summary>
public enum WsFedTokenType { Saml11, Saml20 }
