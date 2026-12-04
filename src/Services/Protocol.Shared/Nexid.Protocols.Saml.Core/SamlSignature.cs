using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace Nexid.Protocols.Saml.Core;

/// <summary>Enveloped XML-DSig over a SAML element (RSA-SHA256, exclusive C14N) and strict verification.</summary>
public static class SamlSignature
{
    private static readonly HashSet<string> AllowedSignatureMethods =
        [SamlNs.RsaSha256, SamlNs.RsaSha384, SamlNs.RsaSha512, SamlNs.EcdsaSha256, SamlNs.EcdsaSha384, SamlNs.EcdsaSha512];

    private static readonly HashSet<string> AllowedDigestMethods =
        [SignedXml.XmlDsigSHA256Url, SignedXml.XmlDsigSHA384Url, SignedXml.XmlDsigSHA512Url];

    private static readonly HashSet<string> AllowedTransforms =
        [SignedXml.XmlDsigEnvelopedSignatureTransformUrl, SignedXml.XmlDsigExcC14NTransformUrl, SignedXml.XmlDsigExcC14NWithCommentsTransformUrl,
         SignedXml.XmlDsigC14NTransformUrl];

    /// <summary>Signs <paramref name="element"/> in place; the signature is inserted after its Issuer (schema order).</summary>
    public static void Sign(XmlElement element, X509Certificate2 certificate)
    {
        var id = element.GetAttribute("ID");
        if (string.IsNullOrEmpty(id)) throw new InvalidOperationException("The element to sign has no ID.");
        using var key = certificate.GetRSAPrivateKey() ?? throw new InvalidOperationException("The signing certificate has no RSA private key.");

        var signed = new IdSignedXml(element) { SigningKey = key };
        signed.SignedInfo!.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
        signed.SignedInfo.SignatureMethod = SamlNs.RsaSha256;
        var reference = new Reference("#" + id) { DigestMethod = SignedXml.XmlDsigSHA256Url };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        reference.AddTransform(new XmlDsigExcC14NTransform());
        signed.AddReference(reference);
        var keyInfo = new KeyInfo();
        keyInfo.AddClause(new KeyInfoX509Data(certificate));
        signed.KeyInfo = keyInfo;
        signed.ComputeSignature();

        var signature = element.OwnerDocument.ImportNode(signed.GetXml(), true);
        var issuer = SamlXml.Child(element, SamlNs.Assertion, "Issuer");
        if (issuer is not null) element.InsertAfter(signature, issuer);
        else element.PrependChild(signature);
    }

    public static bool HasSignature(XmlElement element) => SamlXml.Children(element, SamlNs.DSig, "Signature").Any();

    /// <summary>
    /// True when <paramref name="element"/> carries exactly one enveloped signature, with a single reference to its own ID,
    /// only canonicalization/enveloped transforms, no SHA-1, valid under one of <paramref name="certificates"/>.
    /// Callers must then consume this exact element (not one found by searching the document again).
    /// </summary>
    public static bool Verify(XmlElement element, IEnumerable<X509Certificate2> certificates)
    {
        var signatures = SamlXml.Children(element, SamlNs.DSig, "Signature").ToList();
        var id = element.GetAttribute("ID");
        if (signatures.Count != 1 || string.IsNullOrEmpty(id)) return false;

        try
        {
            var signed = new IdSignedXml(element);
            signed.LoadXml(signatures[0]);
            if (signed.SignedInfo is not { } info || info.References.Count != 1 || !AllowedSignatureMethods.Contains(info.SignatureMethod ?? "")) return false;
            var reference = (Reference)info.References[0]!;
            if (reference.Uri != "#" + id || !AllowedDigestMethods.Contains(reference.DigestMethod ?? "")) return false;
            foreach (Transform t in reference.TransformChain)
                if (!AllowedTransforms.Contains(t.Algorithm ?? "")) return false;
            // The resolver must land on this very element (IDs are unique, so anything else is a wrapping attempt).
            if (!ReferenceEquals(signed.GetIdElement(element.OwnerDocument, id), element)) return false;

            foreach (var cert in certificates)
                if (signed.CheckSignature(cert, verifySignatureOnly: true)) return true;
            return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
