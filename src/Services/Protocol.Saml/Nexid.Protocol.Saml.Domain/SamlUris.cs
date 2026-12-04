namespace Nexid.Protocol.Saml.Domain;

public static class SamlUris
{
    public static string For(NameIdFormat format) => format switch
    {
        NameIdFormat.EmailAddress => "urn:oasis:names:tc:SAML:1.1:nameid-format:emailAddress",
        NameIdFormat.Persistent => "urn:oasis:names:tc:SAML:2.0:nameid-format:persistent",
        NameIdFormat.Transient => "urn:oasis:names:tc:SAML:2.0:nameid-format:transient",
        _ => "urn:oasis:names:tc:SAML:1.1:nameid-format:unspecified",
    };

    /// <summary>Null for an absent or unsupported format URN.</summary>
    public static NameIdFormat? Parse(string? urn) => urn switch
    {
        "urn:oasis:names:tc:SAML:1.1:nameid-format:emailAddress" => NameIdFormat.EmailAddress,
        "urn:oasis:names:tc:SAML:2.0:nameid-format:persistent" => NameIdFormat.Persistent,
        "urn:oasis:names:tc:SAML:2.0:nameid-format:transient" => NameIdFormat.Transient,
        "urn:oasis:names:tc:SAML:1.1:nameid-format:unspecified" => NameIdFormat.Unspecified,
        _ => null,
    };
}
