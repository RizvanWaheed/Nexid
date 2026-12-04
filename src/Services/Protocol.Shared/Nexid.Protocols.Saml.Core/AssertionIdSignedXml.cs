using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Text.RegularExpressions;
using System.Xml;

namespace Nexid.Protocols.Saml.Core;

/// <summary>SignedXml for SAML 1.1, whose assertions are identified by <c>AssertionID</c>.</summary>
internal sealed partial class AssertionIdSignedXml(XmlElement element) : SignedXml(element)
{
    public override XmlElement? GetIdElement(XmlDocument? document, string idValue)
    {
        if (document is null || !NcName().IsMatch(idValue)) return null;
        var matches = document.SelectNodes($"//*[@AssertionID='{idValue}']");
        if (matches is null || matches.Count == 0) return null;
        if (matches.Count > 1) throw new CryptographicException("Duplicate AssertionID.");
        return matches[0] as XmlElement;
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_.\-]{0,127}$")]
    private static partial Regex NcName();
}
