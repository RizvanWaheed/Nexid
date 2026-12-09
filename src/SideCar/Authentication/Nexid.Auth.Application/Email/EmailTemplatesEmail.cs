using System.Text.Encodings.Web;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Email;

/// <summary>
/// Transactional e-mails in the recipient's language (<see cref="EmailTextEmail"/>): the user's profile locale when the tenant
/// offers it, otherwise the tenant default, otherwise English. <c>{tenant}</c> and <c>{product}</c> are substituted after
/// HTML encoding; the tenant name is shown in bold in the body.
/// </summary>
public static class EmailTemplatesEmail
{
    public static (string Subject, string Html) ConfirmEmail(string product, string tenantName, string link, string? locale = null)
    {
        var x = EmailTextEmail.For(locale);
        return (Plain(x["confirm.subject"], tenantName), Layout(x, product, $"""
            <p>{Rich(x["confirm.intro"], tenantName)}</p>
            <p><a href="{Enc(link)}">{Enc(x["confirm.action"])}</a></p>
            <p>{Enc(x["confirm.note"])}</p>
            """));
    }

    public static (string Subject, string Html) ResetPassword(string product, string tenantName, string link, string? locale = null)
    {
        var x = EmailTextEmail.For(locale);
        return (Plain(x["reset.subject"], tenantName), Layout(x, product, $"""
            <p>{Rich(x["reset.intro"], tenantName)}</p>
            <p><a href="{Enc(link)}">{Enc(x["reset.action"])}</a></p>
            <p>{Enc(x["reset.note"])}</p>
            """));
    }

    public static (string Subject, string Html) Invitation(string product, string tenantName, string link, string? locale = null)
    {
        var x = EmailTextEmail.For(locale);
        return (Plain(x["invite.subject"], tenantName), Layout(x, product, $"""
            <p>{Rich(x["invite.intro"], tenantName)}</p>
            <p><a href="{Enc(link)}">{Enc(x["invite.action"])}</a></p>
            """));
    }

    /// <summary>A one-time sign-in or verification code.</summary>
    public static (string Subject, string Html) Code(string product, string tenantName, string code, string? locale = null)
    {
        var x = EmailTextEmail.For(locale);
        return (Plain(x["code.subject"], tenantName), Layout(x, product, $"""
            <p>{Rich(x["code.intro"], tenantName)}</p>
            <p style="font-size:28px;font-weight:700;letter-spacing:6px;font-family:ui-monospace,Consolas,monospace">{Enc(code)}</p>
            <p>{Enc(x["code.note"])}</p>
            """));
    }

    /// <summary>A single-use sign-in link (passwordless).</summary>
    public static (string Subject, string Html) MagicLink(string product, string tenantName, string link, string? locale = null)
    {
        var x = EmailTextEmail.For(locale);
        return (Plain(x["link.subject"], tenantName), Layout(x, product, $"""
            <p>{Rich(x["link.intro"], tenantName)}</p>
            <p><a href="{Enc(link)}">{Enc(x["link.action"])}</a></p>
            <p>{Enc(x["link.note"])}</p>
            """));
    }

    /// <summary>
    /// An application asks for the user's approval (CIBA): who asks, the binding message to compare with what the
    /// application shows, and a link to My Account › Agent approvals.
    /// </summary>
    public static (string Subject, string Html) Approval(string product, string tenantName, string client, string? bindingMessage, string link, string? locale = null)
    {
        var x = EmailTextEmail.For(locale);
        var binding = string.IsNullOrEmpty(bindingMessage) ? "" : $"""
            <p>{Enc(x["approval.binding"])}</p>
            <p style="font-size:20px;font-weight:600;padding:12px 16px;border:1px solid #e2e8f0;border-radius:8px">{Enc(bindingMessage)}</p>
            """;
        return (Fill(x["approval.subject"], client, tenantName), Layout(x, product, $"""
            <p>{Strong(x["approval.intro"], client, tenantName)}</p>
            {binding}
            <p><a href="{Enc(link)}">{Enc(x["approval.action"])}</a></p>
            <p>{Enc(x["approval.note"])}</p>
            """));
    }

    /// <summary>Plain-text SMS: an application asks for the user's approval, with the link to answer.</summary>
    public static string SmsApproval(string tenantName, string client, string link, string? locale = null) =>
        Fill(EmailTextEmail.For(locale)["sms.approval"], client, tenantName).Replace("{link}", link, StringComparison.Ordinal);

    private static string Fill(string template, string client, string tenant) =>
        template.Replace("{client}", client, StringComparison.Ordinal).Replace("{tenant}", tenant, StringComparison.Ordinal);

    private static string Strong(string template, string client, string tenant) =>
        Enc(template).Replace(Enc("{client}"), "<strong>" + Enc(client) + "</strong>", StringComparison.Ordinal)
            .Replace(Enc("{tenant}"), "<strong>" + Enc(tenant) + "</strong>", StringComparison.Ordinal);

    /// <summary>Plain-text SMS with a verification code.</summary>
    public static string SmsCode(string tenantName, string code, string? locale = null) =>
        EmailTextEmail.For(locale)["sms.code"].Replace("{tenant}", tenantName, StringComparison.Ordinal).Replace("{code}", code, StringComparison.Ordinal);

    private static string Enc(string s) => HtmlEncoder.Default.Encode(s);
    private static string Plain(string template, string tenant) => template.Replace("{tenant}", tenant, StringComparison.Ordinal);
    private static string Rich(string template, string tenant) =>
        Enc(template).Replace(Enc("{tenant}"), "<strong>" + Enc(tenant) + "</strong>", StringComparison.Ordinal);

    private static string Layout(EmailTextEmail x, string product, string body)
    {
        var info = LocalesDomain.All.First(l => l.Code == x.Locale);
        return $"""
            <!doctype html><html lang="{x.Locale}" dir="{(info.RightToLeft ? "rtl" : "ltr")}"><body style="font-family:system-ui,-apple-system,Segoe UI,sans-serif;color:#0f172a;max-width:560px;margin:auto;padding:24px">
            {body}
            <hr style="border:none;border-top:1px solid #e2e8f0;margin:24px 0"><p style="color:#64748b;font-size:12px">{Enc(x["footer"]).Replace(Enc("{product}"), Enc(product), StringComparison.Ordinal)}</p>
            </body></html>
            """;
    }
}
