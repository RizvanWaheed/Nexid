using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Nexid.Protocols.Saml.Core;

/// <summary>HTTP-Redirect (DEFLATE + query signature) and HTTP-POST (base64 + enveloped signature) encodings.</summary>
public static class SamlBindings
{
    public static string Deflate(string xml)
    {
        using var output = new MemoryStream();
        using (var deflate = new DeflateStream(output, CompressionLevel.Optimal, leaveOpen: true))
            deflate.Write(Encoding.UTF8.GetBytes(xml));
        return Convert.ToBase64String(output.ToArray());
    }

    public static string Inflate(string base64)
    {
        byte[] data;
        try
        {
            data = Convert.FromBase64String(base64);
        }
        catch (FormatException ex)
        {
            throw new SamlFormatException("The SAML message is not valid base64.", ex);
        }

        using var input = new MemoryStream(data);
        using var deflate = new DeflateStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        var buffer = new byte[8192];
        try
        {
            int read;
            while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
            {
                output.Write(buffer, 0, read);
                if (output.Length > SamlXml.MaxMessageChars) throw new SamlFormatException("The SAML message is too large.");
            }
        }
        catch (InvalidDataException ex)
        {
            throw new SamlFormatException("The SAML message is not valid DEFLATE data.", ex);
        }
        return Encoding.UTF8.GetString(output.ToArray());
    }

    public static string DecodePost(string base64)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64);
            if (bytes.Length > SamlXml.MaxMessageChars) throw new SamlFormatException("The SAML message is too large.");
            return Encoding.UTF8.GetString(bytes);
        }
        catch (FormatException ex)
        {
            throw new SamlFormatException("The SAML message is not valid base64.", ex);
        }
    }

    public static string EncodePost(string xml) => Convert.ToBase64String(Encoding.UTF8.GetBytes(xml));

    /// <summary>Builds an HTTP-Redirect URL, signing the query string (SAML Bindings §3.4.4.1) when a key is supplied.</summary>
    public static string RedirectUrl(string destination, string parameter, string xml, string? relayState, X509Certificate2? signingCertificate)
    {
        var q = new StringBuilder();
        q.Append(parameter).Append('=').Append(Uri.EscapeDataString(Deflate(xml)));
        if (!string.IsNullOrEmpty(relayState)) q.Append("&RelayState=").Append(Uri.EscapeDataString(relayState));
        if (signingCertificate is not null)
        {
            q.Append("&SigAlg=").Append(Uri.EscapeDataString(SamlNs.RsaSha256));
            using var rsa = signingCertificate.GetRSAPrivateKey() ?? throw new InvalidOperationException("The signing certificate has no RSA private key.");
            var signature = rsa.SignData(Encoding.UTF8.GetBytes(q.ToString()), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            q.Append("&Signature=").Append(Uri.EscapeDataString(Convert.ToBase64String(signature)));
        }
        return destination + (destination.Contains('?') ? '&' : '?') + q;
    }

    /// <summary>
    /// Verifies an HTTP-Redirect signature over the raw (still URL-encoded) query values, exactly as the sender produced them.
    /// Returns false when unsigned. SHA-1 is rejected.
    /// </summary>
    public static bool VerifyRedirect(string rawQuery, IEnumerable<X509Certificate2> certificates)
    {
        var raw = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in rawQuery.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = part.IndexOf('=');
            var key = WebUtility.UrlDecode(eq < 0 ? part : part[..eq]);
            if (!raw.TryAdd(key, eq < 0 ? string.Empty : part[(eq + 1)..])) return false; // duplicated parameters: reject
        }
        if (!raw.TryGetValue("Signature", out var sigRaw) || !raw.TryGetValue("SigAlg", out var algRaw)) return false;
        var messageKey = raw.ContainsKey("SAMLRequest") ? "SAMLRequest" : raw.ContainsKey("SAMLResponse") ? "SAMLResponse" : null;
        if (messageKey is null) return false;

        var signed = new StringBuilder().Append(messageKey).Append('=').Append(raw[messageKey]);
        if (raw.TryGetValue("RelayState", out var relay)) signed.Append("&RelayState=").Append(relay);
        signed.Append("&SigAlg=").Append(algRaw);
        var data = Encoding.UTF8.GetBytes(signed.ToString());

        byte[] signature;
        try
        {
            signature = Convert.FromBase64String(WebUtility.UrlDecode(sigRaw));
        }
        catch (FormatException)
        {
            return false;
        }

        var algorithm = WebUtility.UrlDecode(algRaw);
        var (hash, ecdsa) = algorithm switch
        {
            SamlNs.RsaSha256 => (HashAlgorithmName.SHA256, false),
            SamlNs.RsaSha384 => (HashAlgorithmName.SHA384, false),
            SamlNs.RsaSha512 => (HashAlgorithmName.SHA512, false),
            SamlNs.EcdsaSha256 => (HashAlgorithmName.SHA256, true),
            SamlNs.EcdsaSha384 => (HashAlgorithmName.SHA384, true),
            SamlNs.EcdsaSha512 => (HashAlgorithmName.SHA512, true),
            _ => (default(HashAlgorithmName), false),
        };
        if (hash == default) return false;

        foreach (var cert in certificates)
        {
            if (ecdsa)
            {
                using var key = cert.GetECDsaPublicKey();
                if (key?.VerifyData(data, signature, hash, DSASignatureFormat.Rfc3279DerSequence) == true ||
                    key?.VerifyData(data, signature, hash) == true) return true;
            }
            else
            {
                using var key = cert.GetRSAPublicKey();
                if (key?.VerifyData(data, signature, hash, RSASignaturePadding.Pkcs1) == true) return true;
            }
        }
        return false;
    }
}
