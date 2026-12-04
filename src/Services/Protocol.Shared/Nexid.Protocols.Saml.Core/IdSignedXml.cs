using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Text.RegularExpressions;
using System.Xml;

namespace Nexid.Protocols.Saml.Core;

/// <summary>
/// SignedXml that resolves references only through SAML's <c>ID</c> attribute and refuses documents with duplicate IDs —
/// the precondition for the signature-wrapping (XSW) defences in <see cref="SamlSignature"/>.
/// </summary>
internal sealed partial class IdSignedXml : SignedXml
{
    public IdSignedXml(XmlElement element) : base(element) { }

    public override XmlElement? GetIdElement(XmlDocument? document, string idValue)
    {
        if (document is null || !NcName().IsMatch(idValue)) return null;
        var matches = document.SelectNodes($"//*[@ID='{idValue}']");
        if (matches is null || matches.Count == 0) return null;
        if (matches.Count > 1) throw new CryptographicException("Duplicate ID in signed document.");
        return matches[0] as XmlElement;
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_.\-]{0,127}$")]
    private static partial Regex NcName();
}
