using System.Security.Cryptography.X509Certificates;
using System.Xml;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;
using Nexid.Protocols.Saml.Core;

namespace Nexid.Protocol.Saml.Infrastructure.Adapters;

/// <summary>SAML 2.0 messages over Nexid.Protocols.Saml.Core. Every parse failure surfaces as <see cref="SamlProtocolException"/>.</summary>
public sealed class SamlCodecAdapters(TimeProvider time) : ISamlCodecAbstractions
{
    public SamlAuthnRequestContracts ReadAuthnRequest(SamlEnvelopeContracts envelope) => Guard(() =>
    {
        var root = SamlXml.Root(SamlXml.Load(Decode(envelope)), SamlNs.Protocol, "AuthnRequest");
        RequireVersion(root);
        var policy = SamlXml.Child(root, SamlNs.Protocol, "NameIDPolicy");
        var requested = SamlXml.Child(root, SamlNs.Protocol, "RequestedAuthnContext");
        return new SamlAuthnRequestContracts(
            SamlXml.Attr(root, "ID") ?? throw new SamlFormatException("The AuthnRequest has no ID."),
            Issuer(root),
            SamlXml.Instant(root, "IssueInstant"),
            SamlXml.Attr(root, "Destination"),
            SamlXml.Attr(root, "AssertionConsumerServiceURL"),
            int.TryParse(SamlXml.Attr(root, "AssertionConsumerServiceIndex"), out var index) ? index : null,
            SamlXml.Attr(root, "ProtocolBinding"),
            policy is null ? null : SamlXml.Attr(policy, "Format"),
            Bool(root, "ForceAuthn"),
            Bool(root, "IsPassive"),
            requested is null ? [] : SamlXml.Children(requested, SamlNs.Assertion, "AuthnContextClassRef").Select(SamlXml.Text).OfType<string>().ToList(),
            HasSignature(envelope, root));
    });

    public SamlLogoutMessageContracts ReadLogoutMessage(SamlEnvelopeContracts envelope) => Guard(() =>
    {
        var root = SamlXml.Root(SamlXml.Load(Decode(envelope)), SamlNs.Protocol, "LogoutRequest", "LogoutResponse");
        RequireVersion(root);
        var id = SamlXml.Attr(root, "ID") ?? throw new SamlFormatException("The logout message has no ID.");
        if (root.LocalName == "LogoutRequest")
        {
            if (SamlXml.Child(root, SamlNs.Assertion, "EncryptedID") is not null) throw new SamlFormatException("Encrypted NameIDs are not supported.");
            var nameId = SamlXml.Text(SamlXml.Child(root, SamlNs.Assertion, "NameID")) ?? throw new SamlFormatException("The LogoutRequest has no NameID.");
            var indexes = SamlXml.Children(root, SamlNs.Protocol, "SessionIndex").Select(SamlXml.Text).OfType<string>().ToList();
            if (SamlXml.Instant(root, "NotOnOrAfter") is { } expiry && expiry < time.GetUtcNow()) throw new SamlFormatException("The LogoutRequest has expired.");
            return new SamlLogoutMessageContracts(true, id, Issuer(root), SamlXml.Attr(root, "Destination"), nameId, indexes, null, null, HasSignature(envelope, root));
        }
        return new SamlLogoutMessageContracts(false, id, Issuer(root), SamlXml.Attr(root, "Destination"), null, [], SamlXml.Attr(root, "InResponseTo"),
            StatusCode(root).Top, HasSignature(envelope, root));
    });

    public bool VerifySignature(SamlEnvelopeContracts envelope, IReadOnlyList<string> certificates)
    {
        if (certificates.Count == 0) return false;
        var certs = SamlCertificates.Public(certificates);
        try
        {
            if (envelope.Binding == SamlBindingType.Redirect) return envelope.RawQuery is { } q && SamlBindings.VerifyRedirect(q, certs);
            return SamlSignature.Verify(SamlXml.Load(Decode(envelope)).DocumentElement!, certs);
        }
        catch (SamlFormatException)
        {
            return false;
        }
        finally
        {
            foreach (var c in certs) c.Dispose();
        }
    }

    public SamlOutboundContracts WriteResponse(SamlResponseModelContracts model, SamlKeyMaterialContracts key)
    {
        using var cert = SamlCertificates.WithKey(key.CertificatePem, key.PrivateKeyPem);
        var now = time.GetUtcNow();
        var doc = SamlXml.NewDocument();
        var root = Saml2Writer.ProtocolMessage(doc, "Response", SamlXml.NewId(), model.Issuer, now, model.Destination, model.InResponseTo);
        Saml2Writer.Status(root, model.Status, model.SubStatus, model.StatusMessage);

        if (model.Assertion is { } a)
        {
            var assertion = Saml2Writer.Assertion(root, new Saml2AssertionSpec(SamlXml.NewId(), model.Issuer, now, a.NameId, a.NameIdFormat,
                SpNameQualifier: null, a.Recipient, model.InResponseTo, now.AddMinutes(-1), now + a.Lifetime, a.Audience, a.AuthnInstant, a.SessionIndex,
                a.AuthnContextClassRef, a.Attributes.Select(x => new Saml2AttributeSpec(x.Name, x.NameFormat, x.FriendlyName, x.Values)).ToList()));
            if (model.SignAssertion) SamlSignature.Sign(assertion, cert);
            if (model.EncryptionCertificate is { } encryption)
            {
                using var recipient = SamlCertificates.Public(encryption);
                SamlEncryption.Encrypt(assertion, recipient);
            }
        }
        // Error responses are always signed so the SP can trust the status.
        if (model.SignResponse || model.Assertion is null) SamlSignature.Sign(root, cert);
        return Post(model.Destination, "SAMLResponse", doc.OuterXml, model.RelayState);
    }

    public SamlOutboundContracts WriteLogoutRequest(SamlLogoutRequestModelContracts model, SamlKeyMaterialContracts key)
    {
        var now = time.GetUtcNow();
        var doc = SamlXml.NewDocument();
        var root = Saml2Writer.ProtocolMessage(doc, "LogoutRequest", model.Id, model.Issuer, now, model.Destination, null);
        root.SetAttribute("NotOnOrAfter", SamlXml.Format(now.AddMinutes(5)));
        SamlXml.Add(root, "saml", SamlNs.Assertion, "NameID", model.NameId).SetAttribute("Format", model.NameIdFormat);
        SamlXml.Add(root, "samlp", SamlNs.Protocol, "SessionIndex", model.SessionIndex);
        return Send(doc, root, model.Destination, model.Binding, "SAMLRequest", model.RelayState, key, sign: true);
    }

    public SamlOutboundContracts WriteLogoutResponse(SamlLogoutResponseModelContracts model, SamlKeyMaterialContracts key)
    {
        var doc = SamlXml.NewDocument();
        var root = Saml2Writer.ProtocolMessage(doc, "LogoutResponse", SamlXml.NewId(), model.Issuer, time.GetUtcNow(), model.Destination, model.InResponseTo);
        Saml2Writer.Status(root, model.Status, null, null);
        return Send(doc, root, model.Destination, model.Binding, "SAMLResponse", model.RelayState, key, sign: true);
    }

    public SamlOutboundContracts WriteAuthnRequest(SamlAuthnRequestModelContracts model, SamlKeyMaterialContracts key)
    {
        var doc = SamlXml.NewDocument();
        var root = Saml2Writer.ProtocolMessage(doc, "AuthnRequest", model.Id, model.Issuer, time.GetUtcNow(), model.Destination, null);
        root.SetAttribute("AssertionConsumerServiceURL", model.AcsUrl);
        root.SetAttribute("ProtocolBinding", SamlNs.BindingPost);
        var policy = SamlXml.Add(root, "samlp", SamlNs.Protocol, "NameIDPolicy");
        policy.SetAttribute("AllowCreate", "true");
        if (model.NameIdFormat is not null) policy.SetAttribute("Format", model.NameIdFormat);
        return Send(doc, root, model.Destination, model.Binding, "SAMLRequest", model.RelayState, key, model.Sign);
    }

    public SamlAssertionResultContracts ReadResponse(SamlEnvelopeContracts envelope, SamlResponseExpectationsContracts exp, SamlKeyMaterialContracts decryptionKey)
    {
        if (envelope.Binding != SamlBindingType.Post) throw new SamlProtocolException(SamlStatusCodes.Requester, "SAML responses must use HTTP-POST.");
        var certs = SamlCertificates.Public(exp.IdpCertificates);
        try
        {
            return Guard(() => ValidateResponse(envelope, exp, certs, decryptionKey));
        }
        finally
        {
            foreach (var c in certs) c.Dispose();
        }
    }

    private static SamlAssertionResultContracts ValidateResponse(SamlEnvelopeContracts envelope, SamlResponseExpectationsContracts exp, IReadOnlyList<X509Certificate2> certs,
        SamlKeyMaterialContracts decryptionKey)
    {
        var doc = SamlXml.Load(SamlBindings.DecodePost(envelope.Message));
        var root = SamlXml.Root(doc, SamlNs.Protocol, "Response");
        RequireVersion(root);

        var responseIssuer = SamlXml.Text(SamlXml.Child(root, SamlNs.Assertion, "Issuer"));
        if (responseIssuer is not null && responseIssuer != exp.IdpEntityId) throw new SamlFormatException("The response comes from an unexpected issuer.");
        var (status, subStatus) = StatusCode(root);
        if (status != SamlNs.StatusSuccess)
            throw new SamlProtocolException(status ?? SamlStatusCodes.Responder, $"The identity provider returned {subStatus ?? status}.", subStatus);

        var responseSigned = SamlSignature.HasSignature(root);
        if (responseSigned && !SamlSignature.Verify(root, certs)) throw new SamlFormatException("The response signature is invalid.");
        var destination = SamlXml.Attr(root, "Destination");
        if (destination is not null ? destination != exp.AcsUrl : responseSigned) throw new SamlFormatException("The response Destination does not match this ACS.");
        if (exp.InResponseTo is not null && SamlXml.Attr(root, "InResponseTo") != exp.InResponseTo)
            throw new SamlFormatException("The response does not answer the pending request.");

        var plain = SamlXml.Children(root, SamlNs.Assertion, "Assertion").ToList();
        var encrypted = SamlXml.Children(root, SamlNs.Assertion, "EncryptedAssertion").ToList();
        if (plain.Count + encrypted.Count != 1) throw new SamlFormatException("The response must contain exactly one assertion.");
        XmlElement assertion;
        if (encrypted.Count == 1)
        {
            using var own = SamlCertificates.WithKey(decryptionKey.CertificatePem, decryptionKey.PrivateKeyPem);
            using var rsa = own.GetRSAPrivateKey()!;
            assertion = SamlEncryption.Decrypt(encrypted[0], rsa);
        }
        else assertion = plain[0];

        // Only the element whose signature was verified is consumed (no re-query of the document): XSW defence.
        var assertionSigned = SamlSignature.HasSignature(assertion);
        if (assertionSigned && !SamlSignature.Verify(assertion, certs)) throw new SamlFormatException("The assertion signature is invalid.");
        if (!assertionSigned && (exp.RequireSignedAssertion || !responseSigned)) throw new SamlFormatException("The assertion is not signed.");
        RequireVersion(assertion);
        if (Issuer(assertion) != exp.IdpEntityId) throw new SamlFormatException("The assertion comes from an unexpected issuer.");

        var now = exp.Now;
        var skew = exp.ClockSkew;
        var subject = SamlXml.Single(assertion, SamlNs.Assertion, "Subject");
        if (SamlXml.Child(subject, SamlNs.Assertion, "EncryptedID") is not null) throw new SamlFormatException("Encrypted NameIDs are not supported.");
        var nameIdElement = SamlXml.Single(subject, SamlNs.Assertion, "NameID");
        var nameId = SamlXml.Text(nameIdElement) ?? throw new SamlFormatException("Empty NameID.");

        DateTimeOffset? bearerExpiry = null;
        foreach (var confirmation in SamlXml.Children(subject, SamlNs.Assertion, "SubjectConfirmation"))
        {
            if (SamlXml.Attr(confirmation, "Method") != SamlNs.BearerConfirmation) continue;
            var data = SamlXml.Child(confirmation, SamlNs.Assertion, "SubjectConfirmationData");
            if (data is null || SamlXml.Attr(data, "NotBefore") is not null) continue;
            if (SamlXml.Attr(data, "Recipient") != exp.AcsUrl) continue;
            if (SamlXml.Instant(data, "NotOnOrAfter") is not { } expiry || expiry <= now - skew) continue;
            if (exp.InResponseTo is not null && SamlXml.Attr(data, "InResponseTo") != exp.InResponseTo) continue;
            bearerExpiry = expiry;
            break;
        }
        if (bearerExpiry is null) throw new SamlFormatException("No valid bearer SubjectConfirmation for this ACS.");

        var conditions = SamlXml.Single(assertion, SamlNs.Assertion, "Conditions");
        if (SamlXml.Instant(conditions, "NotBefore") is { } notBefore && notBefore > now + skew) throw new SamlFormatException("The assertion is not yet valid.");
        var notOnOrAfter = SamlXml.Instant(conditions, "NotOnOrAfter");
        if (notOnOrAfter is { } end && end <= now - skew) throw new SamlFormatException("The assertion has expired.");
        var restrictions = SamlXml.Children(conditions, SamlNs.Assertion, "AudienceRestriction").ToList();
        if (restrictions.Count == 0 || restrictions.Any(r => !SamlXml.Children(r, SamlNs.Assertion, "Audience").Any(a => SamlXml.Text(a) == exp.SpEntityId)))
            throw new SamlFormatException("The assertion is not intended for this service provider.");

        var authn = SamlXml.Children(assertion, SamlNs.Assertion, "AuthnStatement").FirstOrDefault()
                    ?? throw new SamlFormatException("The assertion has no AuthnStatement.");
        if (SamlXml.Instant(authn, "SessionNotOnOrAfter") is { } sessionEnd && sessionEnd <= now) throw new SamlFormatException("The IdP session has ended.");
        var contexts = authn.GetElementsByTagName("AuthnContextClassRef", SamlNs.Assertion).OfType<XmlElement>().Select(SamlXml.Text).OfType<string>().ToList();

        var attributes = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var statement in SamlXml.Children(assertion, SamlNs.Assertion, "AttributeStatement"))
        foreach (var attribute in SamlXml.Children(statement, SamlNs.Assertion, "Attribute"))
        {
            var values = SamlXml.Children(attribute, SamlNs.Assertion, "AttributeValue").Select(SamlXml.Text).OfType<string>().ToList();
            if (SamlXml.Attr(attribute, "Name") is { } name) attributes[name] = values;
            if (SamlXml.Attr(attribute, "FriendlyName") is { } friendly) attributes.TryAdd(friendly, values);
        }

        var replayUntil = notOnOrAfter is { } c && c < bearerExpiry.Value ? c : bearerExpiry.Value;
        return new SamlAssertionResultContracts(exp.IdpEntityId, SamlXml.Attr(assertion, "ID") ?? throw new SamlFormatException("The assertion has no ID."),
            replayUntil + skew, nameId, SamlXml.Attr(nameIdElement, "Format"), SamlXml.Attr(authn, "SessionIndex"), attributes, contexts);
    }

    public string WriteMetadata(SamlMetadataModelContracts model, SamlKeyMaterialContracts key)
    {
        using var cert = SamlCertificates.WithKey(key.CertificatePem, key.PrivateKeyPem);
        var endpoints = new List<SamlEndpointSpec>
        {
            new("SingleLogoutService", SamlNs.BindingRedirect, model.SingleLogoutUrl, null, false),
            new("SingleLogoutService", SamlNs.BindingPost, model.SingleLogoutUrl, null, false),
        };
        if (model.IdentityProvider)
        {
            endpoints.Add(new("SingleSignOnService", SamlNs.BindingRedirect, model.SingleSignOnUrl!, null, false));
            endpoints.Add(new("SingleSignOnService", SamlNs.BindingPost, model.SingleSignOnUrl!, null, false));
        }
        else endpoints.Add(new("AssertionConsumerService", SamlNs.BindingPost, model.AcsUrl!, 0, true));

        var keys = model.Certificates.Select(c => new SamlKeySpec(model.IdentityProvider ? "signing" : null, SamlCertificates.Base64Body(c))).ToList();
        var spec = new SamlEntitySpec(model.EntityId, model.IdentityProvider, endpoints, keys, model.NameIdFormats, AuthnRequestsSigned: true, WantAssertionsSigned: true);
        // An IdP that accepts unsigned requests from some SPs must not advertise WantAuthnRequestsSigned; it is enforced per SP.
        if (model.IdentityProvider) spec = spec with { AuthnRequestsSigned = false };
        return SamlMetadata.Write(spec, cert, model.ValidUntil);
    }

    public SamlMetadataInfoContracts ReadMetadata(string xml, bool identityProvider) => Guard(() =>
    {
        var spec = SamlMetadata.Read(xml, identityProvider);
        static SamlBindingType? Binding(string b) => b switch
        {
            SamlNs.BindingRedirect => SamlBindingType.Redirect,
            SamlNs.BindingPost => SamlBindingType.Post,
            _ => null,
        };
        SamlEndpointSpec? Prefer(string kind) => spec.Endpoints.Where(e => e.Kind == kind && Binding(e.Binding) is not null)
            .OrderBy(e => Binding(e.Binding) == SamlBindingType.Redirect ? 0 : 1).FirstOrDefault();

        var acs = spec.Endpoints.Where(e => e.Kind == "AssertionConsumerService" && Binding(e.Binding) == SamlBindingType.Post)
            .Select((e, i) => new AcsEndpoint(e.Location, e.Index ?? i, e.IsDefault, SamlBindingType.Post)).ToList();
        var sso = Prefer("SingleSignOnService");
        var slo = Prefer("SingleLogoutService");
        var signing = spec.Keys.Where(k => k.Use is null or "signing").Select(k => SamlCertificates.ToPem(k.CertificateBase64)).Distinct().ToList();
        var encryption = spec.Keys.Where(k => k.Use == "encryption").Concat(spec.Keys.Where(k => k.Use is null)).Select(k => SamlCertificates.ToPem(k.CertificateBase64))
            .FirstOrDefault();
        return new SamlMetadataInfoContracts(spec.EntityId, acs, sso?.Location, sso is null ? SamlBindingType.Redirect : Binding(sso.Binding)!.Value, slo?.Location,
            slo is null ? SamlBindingType.Redirect : Binding(slo.Binding)!.Value, signing, encryption, spec.NameIdFormats, spec.AuthnRequestsSigned,
            spec.WantAssertionsSigned);
    });

    private static SamlOutboundContracts Send(XmlDocument doc, XmlElement root, string destination, SamlBindingType binding, string parameter, string? relayState,
        SamlKeyMaterialContracts key, bool sign)
    {
        using var cert = sign ? SamlCertificates.WithKey(key.CertificatePem, key.PrivateKeyPem) : null;
        if (binding == SamlBindingType.Redirect) return SamlOutboundContracts.Redirect(SamlBindings.RedirectUrl(destination, parameter, doc.OuterXml, relayState, cert));
        if (cert is not null) SamlSignature.Sign(root, cert);
        return Post(destination, parameter, doc.OuterXml, relayState);
    }

    private static SamlOutboundContracts Post(string destination, string parameter, string xml, string? relayState)
    {
        var fields = new Dictionary<string, string> { [parameter] = SamlBindings.EncodePost(xml) };
        if (!string.IsNullOrEmpty(relayState)) fields["RelayState"] = relayState;
        return new SamlOutboundContracts(true, destination, fields);
    }

    private static string Decode(SamlEnvelopeContracts e) => e.Binding == SamlBindingType.Redirect ? SamlBindings.Inflate(e.Message) : SamlBindings.DecodePost(e.Message);

    private static bool HasSignature(SamlEnvelopeContracts e, XmlElement root) =>
        e.Binding == SamlBindingType.Redirect ? e.RawQuery?.Contains("Signature=", StringComparison.Ordinal) == true : SamlSignature.HasSignature(root);

    private static string Issuer(XmlElement e) => SamlXml.Text(SamlXml.Child(e, SamlNs.Assertion, "Issuer")) ?? throw new SamlFormatException("The message has no Issuer.");

    private static void RequireVersion(XmlElement e)
    {
        if (SamlXml.Attr(e, "Version") != "2.0") throw new SamlFormatException("Only SAML 2.0 messages are supported.");
    }

    private static bool Bool(XmlElement e, string name) => SamlXml.Attr(e, name) is "true" or "1";

    private static (string? Top, string? Sub) StatusCode(XmlElement root)
    {
        var code = SamlXml.Child(root, SamlNs.Protocol, "Status") is { } s ? SamlXml.Child(s, SamlNs.Protocol, "StatusCode") : null;
        if (code is null) return (null, null);
        var sub = SamlXml.Child(code, SamlNs.Protocol, "StatusCode");
        return (SamlXml.Attr(code, "Value"), sub is null ? null : SamlXml.Attr(sub, "Value"));
    }

    private static T Guard<T>(Func<T> parse)
    {
        try
        {
            return parse();
        }
        catch (SamlFormatException ex)
        {
            throw new SamlProtocolException(SamlStatusCodes.Requester, ex.Message);
        }
    }
}
