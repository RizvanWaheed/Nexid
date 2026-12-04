using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace Nexid.Protocols.Saml.Core;

/// <summary>WS-Federation passive requestor tokens: RequestSecurityTokenResponse carrying a signed SAML 1.1 or 2.0 assertion, and STS metadata.</summary>
public static class WsFederationWriter
{
    public const string Saml11Ns = "urn:oasis:names:tc:SAML:1.0:assertion";
    public const string Saml11TokenType = "urn:oasis:names:tc:SAML:1.0:assertion";
    public const string Saml20TokenType = "urn:oasis:names:tc:SAML:2.0:assertion";
    private const string Trust = "http://schemas.xmlsoap.org/ws/2005/02/trust";
    private const string Policy = "http://schemas.xmlsoap.org/ws/2004/09/policy";
    private const string Addressing = "http://www.w3.org/2005/08/addressing";
    private const string Wsu = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd";
    private const string Fed = "http://docs.oasis-open.org/wsfed/federation/200706";
    private const string DefaultClaimNamespace = "urn:nexid:claims";

    /// <summary>Builds the RSTR. <paramref name="writeToken"/> appends and signs the assertion inside RequestedSecurityToken.</summary>
    private static string Rstr(string realm, DateTimeOffset created, DateTimeOffset expires, string tokenType, Action<XmlElement> writeToken)
    {
        var doc = SamlXml.NewDocument();
        var rstr = SamlXml.Add(doc, "t", Trust, "RequestSecurityTokenResponse");
        rstr.SetAttribute("xmlns:t", Trust);
        var lifetime = SamlXml.Add(rstr, "t", Trust, "Lifetime");
        SamlXml.Add(lifetime, "wsu", Wsu, "Created", SamlXml.Format(created)).SetAttribute("xmlns:wsu", Wsu);
        SamlXml.Add(lifetime, "wsu", Wsu, "Expires", SamlXml.Format(expires)).SetAttribute("xmlns:wsu", Wsu);
        var appliesTo = SamlXml.Add(rstr, "wsp", Policy, "AppliesTo");
        appliesTo.SetAttribute("xmlns:wsp", Policy);
        var epr = SamlXml.Add(appliesTo, "wsa", Addressing, "EndpointReference");
        epr.SetAttribute("xmlns:wsa", Addressing);
        SamlXml.Add(epr, "wsa", Addressing, "Address", realm);
        writeToken(SamlXml.Add(rstr, "t", Trust, "RequestedSecurityToken"));
        SamlXml.Add(rstr, "t", Trust, "TokenType", tokenType);
        SamlXml.Add(rstr, "t", Trust, "RequestType", Trust + "/Issue");
        SamlXml.Add(rstr, "t", Trust, "KeyType", "http://schemas.xmlsoap.org/ws/2005/05/identity/NoProofKey");
        return doc.OuterXml;
    }

    public static string Saml20Response(string realm, Saml2AssertionSpec spec, X509Certificate2 signingCertificate) =>
        Rstr(realm, spec.IssueInstant, spec.NotOnOrAfter, Saml20TokenType, container =>
        {
            var assertion = Saml2Writer.Assertion(container, spec);
            SamlSignature.Sign(assertion, signingCertificate);
        });

    public static string Saml11Response(string realm, Saml11AssertionSpec spec, X509Certificate2 signingCertificate) =>
        Rstr(realm, spec.IssueInstant, spec.NotOnOrAfter, Saml11TokenType, container =>
        {
            var a = SamlXml.Add(container, "saml", Saml11Ns, "Assertion");
            a.SetAttribute("xmlns:saml", Saml11Ns);
            a.SetAttribute("MajorVersion", "1");
            a.SetAttribute("MinorVersion", "1");
            a.SetAttribute("AssertionID", spec.Id);
            a.SetAttribute("Issuer", spec.Issuer);
            a.SetAttribute("IssueInstant", SamlXml.Format(spec.IssueInstant));

            var conditions = SamlXml.Add(a, "saml", Saml11Ns, "Conditions");
            conditions.SetAttribute("NotBefore", SamlXml.Format(spec.NotBefore));
            conditions.SetAttribute("NotOnOrAfter", SamlXml.Format(spec.NotOnOrAfter));
            SamlXml.Add(SamlXml.Add(conditions, "saml", Saml11Ns, "AudienceRestrictionCondition"), "saml", Saml11Ns, "Audience", spec.Audience);

            if (spec.Attributes.Count > 0)
            {
                var statement = SamlXml.Add(a, "saml", Saml11Ns, "AttributeStatement");
                Subject(statement, spec);
                foreach (var attr in spec.Attributes)
                {
                    var slash = attr.ClaimType.LastIndexOf('/');
                    var (ns, name) = slash > 0 && attr.ClaimType.Contains("://", StringComparison.Ordinal)
                        ? (attr.ClaimType[..slash], attr.ClaimType[(slash + 1)..])
                        : (DefaultClaimNamespace, attr.ClaimType);
                    var e = SamlXml.Add(statement, "saml", Saml11Ns, "Attribute");
                    e.SetAttribute("AttributeName", name);
                    e.SetAttribute("AttributeNamespace", ns);
                    foreach (var v in attr.Values) SamlXml.Add(e, "saml", Saml11Ns, "AttributeValue", v);
                }
            }

            var authn = SamlXml.Add(a, "saml", Saml11Ns, "AuthenticationStatement");
            authn.SetAttribute("AuthenticationMethod", spec.AuthenticationMethod);
            authn.SetAttribute("AuthenticationInstant", SamlXml.Format(spec.AuthenticationInstant));
            Subject(authn, spec);

            // SAML 1.1 places ds:Signature as the last child and references the AssertionID.
            using var key = signingCertificate.GetRSAPrivateKey() ?? throw new InvalidOperationException("The signing certificate has no RSA private key.");
            var signed = new AssertionIdSignedXml(a) { SigningKey = key };
            signed.SignedInfo!.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
            signed.SignedInfo.SignatureMethod = SamlNs.RsaSha256;
            var reference = new Reference("#" + spec.Id) { DigestMethod = SignedXml.XmlDsigSHA256Url };
            reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
            reference.AddTransform(new XmlDsigExcC14NTransform());
            signed.AddReference(reference);
            var keyInfo = new KeyInfo();
            keyInfo.AddClause(new KeyInfoX509Data(signingCertificate));
            signed.KeyInfo = keyInfo;
            signed.ComputeSignature();
            a.AppendChild(a.OwnerDocument.ImportNode(signed.GetXml(), true));
        });

    private static void Subject(XmlElement parent, Saml11AssertionSpec spec)
    {
        var subject = SamlXml.Add(parent, "saml", Saml11Ns, "Subject");
        var nameId = SamlXml.Add(subject, "saml", Saml11Ns, "NameIdentifier", spec.NameId);
        if (spec.NameIdFormat is not null) nameId.SetAttribute("Format", spec.NameIdFormat);
        var confirmation = SamlXml.Add(subject, "saml", Saml11Ns, "SubjectConfirmation");
        SamlXml.Add(confirmation, "saml", Saml11Ns, "ConfirmationMethod", "urn:oasis:names:tc:SAML:1.0:cm:bearer");
    }

    /// <summary>Signed WS-Federation metadata (SecurityTokenServiceType role) for RPs such as SharePoint, OWIN/WIF and ADFS.</summary>
    public static string Metadata(string entityId, string passiveEndpoint, IReadOnlyList<string> certificatesBase64, IReadOnlyList<string> claimTypes,
        X509Certificate2 signingCertificate, DateTimeOffset validUntil)
    {
        var doc = SamlXml.NewDocument();
        var entity = SamlXml.Add(doc, "md", SamlNs.Metadata, "EntityDescriptor");
        entity.SetAttribute("xmlns:md", SamlNs.Metadata);
        entity.SetAttribute("xmlns:fed", Fed);
        entity.SetAttribute("xmlns:xsi", SamlNs.Xsi);
        entity.SetAttribute("xmlns:wsa", Addressing);
        entity.SetAttribute("ID", SamlXml.NewId());
        entity.SetAttribute("entityID", entityId);
        entity.SetAttribute("validUntil", SamlXml.Format(validUntil));

        var role = SamlXml.Add(entity, "md", SamlNs.Metadata, "RoleDescriptor");
        role.SetAttribute("type", SamlNs.Xsi, "fed:SecurityTokenServiceType");
        role.SetAttribute("protocolSupportEnumeration", Fed);
        foreach (var cert in certificatesBase64)
        {
            var kd = SamlXml.Add(role, "md", SamlNs.Metadata, "KeyDescriptor");
            kd.SetAttribute("use", "signing");
            var ki = SamlXml.Add(kd, "ds", SamlNs.DSig, "KeyInfo");
            ki.SetAttribute("xmlns:ds", SamlNs.DSig);
            SamlXml.Add(SamlXml.Add(ki, "ds", SamlNs.DSig, "X509Data"), "ds", SamlNs.DSig, "X509Certificate", cert);
        }
        var tokenTypes = SamlXml.Add(role, "fed", Fed, "TokenTypesOffered");
        SamlXml.Add(tokenTypes, "fed", Fed, "TokenType").SetAttribute("Uri", Saml11TokenType);
        SamlXml.Add(tokenTypes, "fed", Fed, "TokenType").SetAttribute("Uri", Saml20TokenType);
        var offered = SamlXml.Add(role, "fed", Fed, "ClaimTypesOffered");
        foreach (var claim in claimTypes)
        {
            var ct = SamlXml.Add(offered, "auth", "http://docs.oasis-open.org/wsfed/authorization/200706", "ClaimType");
            ct.SetAttribute("Uri", claim);
            ct.SetAttribute("Optional", "true");
        }
        foreach (var endpointName in new[] { "SecurityTokenServiceEndpoint", "PassiveRequestorEndpoint" })
        {
            var ep = SamlXml.Add(SamlXml.Add(role, "fed", Fed, endpointName), "wsa", Addressing, "EndpointReference");
            SamlXml.Add(ep, "wsa", Addressing, "Address", passiveEndpoint);
        }
        SamlSignature.Sign(entity, signingCertificate);
        return doc.OuterXml;
    }
}
