using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace Nexid.Protocols.Saml.Core;

/// <summary>Auto-submitting HTTP-POST binding page, allowed by a hash-pinned CSP instead of 'unsafe-inline'.</summary>
public static class SamlPostForm
{
    private const string Script = "document.forms[0].submit();";
    private static readonly string ScriptHash = "sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Script)));

    public static string Html(string action, IReadOnlyDictionary<string, string> fields)
    {
        var html = HtmlEncoder.Default;
        var sb = new StringBuilder("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Signing in…</title></head><body>");
        sb.Append("<form method=\"post\" action=\"").Append(html.Encode(action)).Append("\">");
        foreach (var (name, value) in fields)
            sb.Append("<input type=\"hidden\" name=\"").Append(html.Encode(name)).Append("\" value=\"").Append(html.Encode(value)).Append("\">");
        sb.Append("<noscript><p>JavaScript is disabled. Press Continue to proceed.</p><button type=\"submit\">Continue</button></noscript></form>");
        sb.Append("<script>").Append(Script).Append("</script></body></html>");
        return sb.ToString();
    }

    public static string ContentSecurityPolicy(string action)
    {
        var target = Uri.TryCreate(action, UriKind.Absolute, out var uri) ? uri.GetLeftPart(UriPartial.Authority) : "'self'";
        return $"default-src 'none'; script-src '{ScriptHash}'; form-action {target}; frame-ancestors 'none'; base-uri 'none'";
    }
}
