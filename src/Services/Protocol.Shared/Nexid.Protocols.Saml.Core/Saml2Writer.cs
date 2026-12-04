using System.Xml;

namespace Nexid.Protocols.Saml.Core;

/// <summary>Builds SAML 2.0 protocol messages and assertions as DOM (so they can be signed in place).</summary>
public static class Saml2Writer
{
    public static XmlElement Assertion(XmlNode parent, Saml2AssertionSpec s)
    {
        var a = SamlXml.Add(parent, "saml", SamlNs.Assertion, "Assertion");
        a.SetAttribute("xmlns:saml", SamlNs.Assertion);
        a.SetAttribute("ID", s.Id);
        a.SetAttribute("Version", "2.0");
        a.SetAttribute("IssueInstant", SamlXml.Format(s.IssueInstant));
        SamlXml.Add(a, "saml", SamlNs.Assertion, "Issuer", s.Issuer);

        var subject = SamlXml.Add(a, "saml", SamlNs.Assertion, "Subject");
        var nameId = SamlXml.Add(subject, "saml", SamlNs.Assertion, "NameID", s.NameId);
        nameId.SetAttribute("Format", s.NameIdFormat);
        if (s.SpNameQualifier is not null) nameId.SetAttribute("SPNameQualifier", s.SpNameQualifier);
        var confirmation = SamlXml.Add(subject, "saml", SamlNs.Assertion, "SubjectConfirmation");
        confirmation.SetAttribute("Method", SamlNs.BearerConfirmation);
        var data = SamlXml.Add(confirmation, "saml", SamlNs.Assertion, "SubjectConfirmationData");
        data.SetAttribute("NotOnOrAfter", SamlXml.Format(s.NotOnOrAfter));
        if (s.Recipient is not null) data.SetAttribute("Recipient", s.Recipient);
        if (s.InResponseTo is not null) data.SetAttribute("InResponseTo", s.InResponseTo);

        var conditions = SamlXml.Add(a, "saml", SamlNs.Assertion, "Conditions");
        conditions.SetAttribute("NotBefore", SamlXml.Format(s.NotBefore));
        conditions.SetAttribute("NotOnOrAfter", SamlXml.Format(s.NotOnOrAfter));
        var restriction = SamlXml.Add(conditions, "saml", SamlNs.Assertion, "AudienceRestriction");
        SamlXml.Add(restriction, "saml", SamlNs.Assertion, "Audience", s.Audience);

        var authn = SamlXml.Add(a, "saml", SamlNs.Assertion, "AuthnStatement");
        authn.SetAttribute("AuthnInstant", SamlXml.Format(s.AuthnInstant));
        if (s.SessionIndex is not null) authn.SetAttribute("SessionIndex", s.SessionIndex);
        var context = SamlXml.Add(authn, "saml", SamlNs.Assertion, "AuthnContext");
        SamlXml.Add(context, "saml", SamlNs.Assertion, "AuthnContextClassRef", s.AuthnContextClassRef);

        if (s.Attributes.Count > 0)
        {
            var statement = SamlXml.Add(a, "saml", SamlNs.Assertion, "AttributeStatement");
            foreach (var attr in s.Attributes)
            {
                var e = SamlXml.Add(statement, "saml", SamlNs.Assertion, "Attribute");
                e.SetAttribute("Name", attr.Name);
                e.SetAttribute("NameFormat", attr.NameFormat);
                if (attr.FriendlyName is not null) e.SetAttribute("FriendlyName", attr.FriendlyName);
                foreach (var value in attr.Values)
                {
                    var v = SamlXml.Add(e, "saml", SamlNs.Assertion, "AttributeValue", value);
                    v.SetAttribute("xmlns:xs", SamlNs.Xs);
                    v.SetAttribute("xmlns:xsi", SamlNs.Xsi);
                    v.SetAttribute("type", SamlNs.Xsi, "xs:string");
                }
            }
        }
        return a;
    }

    public static XmlElement ProtocolMessage(XmlDocument doc, string name, string id, string issuer, DateTimeOffset now, string? destination, string? inResponseTo)
    {
        var root = SamlXml.Add(doc, "samlp", SamlNs.Protocol, name);
        root.SetAttribute("xmlns:samlp", SamlNs.Protocol);
        root.SetAttribute("xmlns:saml", SamlNs.Assertion);
        root.SetAttribute("ID", id);
        root.SetAttribute("Version", "2.0");
        root.SetAttribute("IssueInstant", SamlXml.Format(now));
        if (destination is not null) root.SetAttribute("Destination", destination);
        if (inResponseTo is not null) root.SetAttribute("InResponseTo", inResponseTo);
        var issuerElement = SamlXml.Add(root, "saml", SamlNs.Assertion, "Issuer", issuer);
        issuerElement.SetAttribute("Format", SamlNs.EntityNameIdFormat);
        return root;
    }

    public static void Status(XmlElement message, string code, string? subCode, string? statusMessage)
    {
        var status = SamlXml.Add(message, "samlp", SamlNs.Protocol, "Status");
        var top = SamlXml.Add(status, "samlp", SamlNs.Protocol, "StatusCode");
        top.SetAttribute("Value", code);
        if (subCode is not null) SamlXml.Add(top, "samlp", SamlNs.Protocol, "StatusCode").SetAttribute("Value", subCode);
        if (statusMessage is not null) SamlXml.Add(status, "samlp", SamlNs.Protocol, "StatusMessage", statusMessage);
    }
}
