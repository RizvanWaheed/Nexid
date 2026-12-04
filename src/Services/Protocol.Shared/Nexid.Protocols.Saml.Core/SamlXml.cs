using System.Globalization;
using System.Xml;

namespace Nexid.Protocols.Saml.Core;

/// <summary>Hardened XML loading (no DTDs, no external entities, bounded size) and small DOM helpers.</summary>
public static class SamlXml
{
    public const int MaxMessageChars = 512 * 1024;

    public static XmlDocument Load(string xml)
    {
        if (xml.Length > MaxMessageChars) throw new SamlFormatException("The SAML message is too large.");
        var doc = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxMessageChars, MaxCharactersFromEntities = 0,
            IgnoreProcessingInstructions = true,
        };
        try
        {
            using var reader = XmlReader.Create(new StringReader(xml), settings);
            doc.Load(reader);
        }
        catch (XmlException ex)
        {
            throw new SamlFormatException("The SAML message is not well-formed XML.", ex);
        }
        return doc;
    }

    public static XmlDocument NewDocument() => new() { PreserveWhitespace = true, XmlResolver = null };

    public static XmlElement Root(XmlDocument doc, string ns, params string[] localNames)
    {
        var root = doc.DocumentElement ?? throw new SamlFormatException("Empty SAML message.");
        if (root.NamespaceURI != ns || !localNames.Contains(root.LocalName))
            throw new SamlFormatException($"Unexpected SAML message <{root.LocalName}>.");
        return root;
    }

    public static IEnumerable<XmlElement> Children(XmlElement parent, string ns, string localName) =>
        parent.ChildNodes.OfType<XmlElement>().Where(e => e.NamespaceURI == ns && e.LocalName == localName);

    public static XmlElement? Child(XmlElement parent, string ns, string localName) => Children(parent, ns, localName).FirstOrDefault();

    public static XmlElement Single(XmlElement parent, string ns, string localName)
    {
        var list = Children(parent, ns, localName).Take(2).ToList();
        return list.Count == 1 ? list[0] : throw new SamlFormatException($"Expected exactly one <{localName}>.");
    }

    public static string? Text(XmlElement? element) => element?.InnerText.Trim() is { Length: > 0 } t ? t : null;

    public static string? Attr(XmlElement element, string name) => element.HasAttribute(name) ? element.GetAttribute(name) : null;

    public static DateTimeOffset? Instant(XmlElement element, string name) =>
        Attr(element, name) is { } v && DateTimeOffset.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var t)
            ? t : null;

    public static string Format(DateTimeOffset t) => t.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);

    /// <summary>SAML IDs are xs:ID (NCName); must not start with a digit.</summary>
    public static string NewId() => "_" + Guid.NewGuid().ToString("N");

    public static XmlElement Add(XmlNode parent, string prefix, string ns, string localName, string? text = null)
    {
        var doc = parent as XmlDocument ?? parent.OwnerDocument!;
        var e = doc.CreateElement(prefix, localName, ns);
        if (text is not null) e.InnerText = text;
        parent.AppendChild(e);
        return e;
    }
}
