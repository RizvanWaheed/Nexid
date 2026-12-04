using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace Nexid.Protocols.Saml.Core;

/// <summary>EncryptedAssertion (XML-Enc): AES-256-CBC content key wrapped with RSA-OAEP. RSA PKCS#1 v1.5 key transport is refused.</summary>
public static class SamlEncryption
{
    public static XmlElement Encrypt(XmlElement assertion, X509Certificate2 recipient)
    {
        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.GenerateKey();
        var data = new EncryptedData
        {
            Type = EncryptedXml.XmlEncElementUrl,
            EncryptionMethod = new EncryptionMethod(EncryptedXml.XmlEncAES256Url),
        };
        data.CipherData.CipherValue = new EncryptedXml().EncryptData(assertion, aes, false);

        using var rsa = recipient.GetRSAPublicKey() ?? throw new InvalidOperationException("The encryption certificate has no RSA key.");
        var key = new EncryptedKey
        {
            EncryptionMethod = new EncryptionMethod(EncryptedXml.XmlEncRSAOAEPUrl),
            CipherData = new CipherData(EncryptedXml.EncryptKey(aes.Key, rsa, useOAEP: true)),
        };
        key.KeyInfo.AddClause(new KeyInfoX509Data(recipient));
        data.KeyInfo = new KeyInfo();
        data.KeyInfo.AddClause(new KeyInfoEncryptedKey(key));

        var doc = assertion.OwnerDocument;
        var wrapper = doc.CreateElement("saml", "EncryptedAssertion", SamlNs.Assertion);
        wrapper.AppendChild(doc.ImportNode(data.GetXml(), true));
        assertion.ParentNode!.ReplaceChild(wrapper, assertion);
        return wrapper;
    }

    /// <summary>Replaces an EncryptedAssertion with the decrypted Assertion and returns it.</summary>
    public static XmlElement Decrypt(XmlElement encryptedAssertion, RSA privateKey)
    {
        var dataElement = SamlXml.Single(encryptedAssertion, SamlNs.XmlEnc, "EncryptedData");
        var data = new EncryptedData();
        data.LoadXml(dataElement);

        var key = data.KeyInfo?.OfType<KeyInfoEncryptedKey>().Select(k => k.EncryptedKey).FirstOrDefault();
        if (key is null && SamlXml.Child(encryptedAssertion, SamlNs.XmlEnc, "EncryptedKey") is { } sibling)
        {
            key = new EncryptedKey();
            key.LoadXml(sibling);
        }
        if (key?.CipherData.CipherValue is null) throw new SamlFormatException("The encrypted assertion has no encrypted key.");
        var keyAlgorithm = key.EncryptionMethod?.KeyAlgorithm;
        if (keyAlgorithm is not (EncryptedXml.XmlEncRSAOAEPUrl or "http://www.w3.org/2009/xmlenc11#rsa-oaep"))
            throw new SamlFormatException("Only RSA-OAEP key transport is accepted.");

        byte[] contentKey;
        try
        {
            contentKey = EncryptedXml.DecryptKey(key.CipherData.CipherValue, privateKey, useOAEP: true);
        }
        catch (CryptographicException ex)
        {
            throw new SamlFormatException("The assertion is not encrypted for this service provider.", ex);
        }

        using var aes = Aes.Create();
        var expectedBits = data.EncryptionMethod?.KeyAlgorithm switch
        {
            EncryptedXml.XmlEncAES128Url => 128,
            EncryptedXml.XmlEncAES192Url => 192,
            EncryptedXml.XmlEncAES256Url => 256,
            _ => throw new SamlFormatException("Unsupported content encryption algorithm (AES-CBC expected)."),
        };
        if (contentKey.Length * 8 != expectedBits) throw new SamlFormatException("Content key length mismatch.");
        aes.Key = contentKey;

        var exml = new EncryptedXml(encryptedAssertion.OwnerDocument);
        byte[] plain;
        try
        {
            plain = exml.DecryptData(data, aes);
        }
        catch (CryptographicException ex)
        {
            throw new SamlFormatException("The assertion could not be decrypted.", ex);
        }
        exml.ReplaceData(dataElement, plain);
        var assertion = SamlXml.Single(encryptedAssertion, SamlNs.Assertion, "Assertion");
        encryptedAssertion.ParentNode!.ReplaceChild(assertion, encryptedAssertion);
        return assertion;
    }
}
