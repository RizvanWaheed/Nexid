namespace Nexid.Protocols.Saml.Core;

public static class SamlNs
{
    public const string Protocol = "urn:oasis:names:tc:SAML:2.0:protocol";
    public const string Assertion = "urn:oasis:names:tc:SAML:2.0:assertion";
    public const string Metadata = "urn:oasis:names:tc:SAML:2.0:metadata";
    public const string DSig = "http://www.w3.org/2000/09/xmldsig#";
    public const string XmlEnc = "http://www.w3.org/2001/04/xmlenc#";
    public const string Xsi = "http://www.w3.org/2001/XMLSchema-instance";
    public const string Xs = "http://www.w3.org/2001/XMLSchema";

    public const string BindingRedirect = "urn:oasis:names:tc:SAML:2.0:bindings:HTTP-Redirect";
    public const string BindingPost = "urn:oasis:names:tc:SAML:2.0:bindings:HTTP-POST";

    public const string BearerConfirmation = "urn:oasis:names:tc:SAML:2.0:cm:bearer";
    public const string EntityNameIdFormat = "urn:oasis:names:tc:SAML:2.0:nameid-format:entity";
    public const string AttrNameFormatUri = "urn:oasis:names:tc:SAML:2.0:attrname-format:uri";
    public const string AttrNameFormatBasic = "urn:oasis:names:tc:SAML:2.0:attrname-format:basic";
    public const string StatusSuccess = "urn:oasis:names:tc:SAML:2.0:status:Success";

    public const string RsaSha256 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256";
    public const string RsaSha384 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha384";
    public const string RsaSha512 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha512";
    public const string EcdsaSha256 = "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha256";
    public const string EcdsaSha384 = "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha384";
    public const string EcdsaSha512 = "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha512";
}
