namespace Nexid.Protocol.Saml.Domain;

/// <summary>How claim names are rendered as SAML attribute names.</summary>
public enum AttributeProfile
{
    /// <summary>Claim names as-is (email, given_name…), NameFormat basic.</summary>
    Basic,
    /// <summary>LDAP/eduPerson OIDs (urn:oid:…), NameFormat uri — SAML2int / InCommon.</summary>
    Oid,
    /// <summary>WS-* claim URIs (http://schemas.xmlsoap.org/…), NameFormat uri — ADFS / Microsoft-style SPs.</summary>
    Microsoft,
}
