using System.Security.Cryptography.X509Certificates;
using System.Xml;

namespace Nexid.Protocols.Saml.Core;

/// <summary>Reads and writes SAML 2.0 metadata (one EntityDescriptor; the first one of an EntitiesDescriptor).</summary>
public static class SamlMetadata
{
    public static SamlEntitySpec Read(string xml, bool identityProvider)
    {
        var doc = SamlXml.Load(xml);
        var root = doc.DocumentElement ?? throw new SamlFormatException("Empty metadata.");
        var entity = root.LocalName == "EntitiesDescriptor"
            ? root.GetElementsByTagName("EntityDescriptor", SamlNs.Metadata).OfType<XmlElement>()
                .FirstOrDefault(e => e.GetElementsByTagName(identityProvider ? "IDPSSODescriptor" : "SPSSODescriptor", SamlNs.Metadata).Count > 0)
            : root;
        if (entity is null || entity.NamespaceURI != SamlNs.Metadata || entity.LocalName != "EntityDescriptor")
            throw new SamlFormatException("No EntityDescriptor found.");
        var entityId = SamlXml.Attr(entity, "entityID") ?? throw new SamlFormatException("The EntityDescriptor has no entityID.");

        var role = SamlXml.Child(entity, SamlNs.Metadata, identityProvider ? "IDPSSODescriptor" : "SPSSODescriptor")
                   ?? throw new SamlFormatException(identityProvider ? "No IDPSSODescriptor found." : "No SPSSODescriptor found.");

        var endpoints = role.ChildNodes.OfType<XmlElement>()
            .Where(e => e.NamespaceURI == SamlNs.Metadata && e.LocalName is "SingleSignOnService" or "AssertionConsumerService" or "SingleLogoutService")
            .Select(e => new SamlEndpointSpec(e.LocalName, SamlXml.Attr(e, "Binding") ?? "", SamlXml.Attr(e, "Location") ?? "",
                int.TryParse(SamlXml.Attr(e, "index"), out var i) ? i : null, SamlXml.Attr(e, "isDefault") == "true"))
            .Where(e => e.Location.Length > 0)
            .ToList();

        var keys = SamlXml.Children(role, SamlNs.Metadata, "KeyDescriptor")
            .SelectMany(k => k.GetElementsByTagName("X509Certificate", SamlNs.DSig).OfType<XmlElement>()
                .Select(c => new SamlKeySpec(SamlXml.Attr(k, "use"), SamlCertificates.Base64Body(c.InnerText))))
            .ToList();

        var formats = SamlXml.Children(role, SamlNs.Metadata, "NameIDFormat").Select(SamlXml.Text).OfType<string>().ToList();
        return new SamlEntitySpec(entityId, identityProvider, endpoints, keys, formats,
            SamlXml.Attr(role, "AuthnRequestsSigned") == "true" || SamlXml.Attr(role, "WantAuthnRequestsSigned") == "true",
            SamlXml.Attr(role, "WantAssertionsSigned") == "true");
    }

    /// <summary>Writes signed metadata for one role.</summary>
    public static string Write(SamlEntitySpec spec, X509Certificate2 signingCertificate, DateTimeOffset validUntil)
    {
        var doc = SamlXml.NewDocument();
        var entity = SamlXml.Add(doc, "md", SamlNs.Metadata, "EntityDescriptor");
        entity.SetAttribute("xmlns:md", SamlNs.Metadata);
        entity.SetAttribute("xmlns:ds", SamlNs.DSig);
        entity.SetAttribute("ID", SamlXml.NewId());
        entity.SetAttribute("entityID", spec.EntityId);
        entity.SetAttribute("validUntil", SamlXml.Format(validUntil));

        var role = SamlXml.Add(entity, "md", SamlNs.Metadata, spec.IsIdentityProvider ? "IDPSSODescriptor" : "SPSSODescriptor");
        role.SetAttribute("protocolSupportEnumeration", SamlNs.Protocol);
        if (spec.IsIdentityProvider) role.SetAttribute("WantAuthnRequestsSigned", spec.AuthnRequestsSigned ? "true" : "false");
        else
        {
            role.SetAttribute("AuthnRequestsSigned", spec.AuthnRequestsSigned ? "true" : "false");
            role.SetAttribute("WantAssertionsSigned", spec.WantAssertionsSigned ? "true" : "false");
        }

        foreach (var key in spec.Keys)
        {
            var kd = SamlXml.Add(role, "md", SamlNs.Metadata, "KeyDescriptor");
            if (key.Use is not null) kd.SetAttribute("use", key.Use);
            var ki = SamlXml.Add(kd, "ds", SamlNs.DSig, "KeyInfo");
            var data = SamlXml.Add(ki, "ds", SamlNs.DSig, "X509Data");
            SamlXml.Add(data, "ds", SamlNs.DSig, "X509Certificate", key.CertificateBase64);
        }

        // Schema order: SingleLogoutService, NameIDFormat, then SingleSignOnService / AssertionConsumerService.
        foreach (var e in spec.Endpoints.Where(e => e.Kind == "SingleLogoutService")) Endpoint(role, e);
        foreach (var f in spec.NameIdFormats) SamlXml.Add(role, "md", SamlNs.Metadata, "NameIDFormat", f);
        foreach (var e in spec.Endpoints.Where(e => e.Kind != "SingleLogoutService")) Endpoint(role, e);

        SamlSignature.Sign(entity, signingCertificate);
        // EntityDescriptor has no Issuer: SamlSignature prepends the signature as its first child, as the schema requires.
        return doc.OuterXml;
    }

    private static void Endpoint(XmlElement role, SamlEndpointSpec e)
    {
        var el = SamlXml.Add(role, "md", SamlNs.Metadata, e.Kind);
        el.SetAttribute("Binding", e.Binding);
        el.SetAttribute("Location", e.Location);
        if (e.Index is int index)
        {
            el.SetAttribute("index", index.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (e.IsDefault) el.SetAttribute("isDefault", "true");
        }
    }
}
