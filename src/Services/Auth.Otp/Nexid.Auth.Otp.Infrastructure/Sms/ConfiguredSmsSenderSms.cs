using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.Options;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Infrastructure.Sms;

/// <summary>
/// Sends SMS through the provider chosen by <c>Nexid:Otp:Sms:Provider</c>: Twilio, a signed webhook, any HTTP SMS API
/// (URL/body template) or the log (development). A provider error is reported to the caller as 502 so the user can retry.
/// </summary>
public sealed class ConfiguredSmsSenderSms(IHttpClientFactory http, IOptions<OtpSettingsOptions> options, ILogger<ConfiguredSmsSenderSms> logger) : ISmsSenderAbstractions
{
    public const string HttpClientName = "otp-sms";

    private SmsSettingsOptions Settings => options.Value.Sms;

    public bool Enabled => Settings.Enabled;

    public async Task SendAsync(string toE164, string text, string tenantSlug, CancellationToken ct)
    {
        var s = Settings;
        switch (s.Provider.Trim().ToLowerInvariant())
        {
            case "log":
                logger.LogWarning("SMS provider 'Log' (development only). SMS to {To}: {Text}", toE164, text);
                return;
            case "twilio":
                await SendAsync(Twilio(s, toE164, text), ct);
                return;
            case "webhook":
                await SendAsync(Webhook(s.Webhook, toE164, text, tenantSlug), ct);
                return;
            case "http":
                await SendAsync(Template(s, toE164, text), ct);
                return;
            default:
                throw new DomainValidationExceptionDomain("SMS is not configured on this installation.");
        }
    }

    private static HttpRequestMessage Twilio(SmsSettingsOptions s, string to, string text)
    {
        var t = s.Twilio;
        if (string.IsNullOrWhiteSpace(t.AccountSid) || string.IsNullOrWhiteSpace(t.AuthToken))
            throw new InvalidOperationException("Nexid:Otp:Sms:Twilio:AccountSid and AuthToken are required.");
        var form = new Dictionary<string, string> { ["To"] = to, ["Body"] = text };
        if (!string.IsNullOrWhiteSpace(t.MessagingServiceSid)) form["MessagingServiceSid"] = t.MessagingServiceSid;
        else form["From"] = t.From ?? s.SenderId ?? throw new InvalidOperationException("Nexid:Otp:Sms:Twilio:From or MessagingServiceSid is required.");
        var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(t.AccountSid)}/Messages.json")
        {
            Content = new FormUrlEncodedContent(form),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{t.AccountSid}:{t.AuthToken}")));
        return request;
    }

    private static HttpRequestMessage Webhook(SmsWebhookSettingsOptions w, string to, string text, string tenantSlug)
    {
        if (string.IsNullOrWhiteSpace(w.Url) || string.IsNullOrWhiteSpace(w.Secret))
            throw new InvalidOperationException("Nexid:Otp:Sms:Webhook:Url and Secret are required.");
        var body = JsonSerializer.Serialize(new { to, text, tenant = tenantSlug });
        var request = new HttpRequestMessage(HttpMethod.Post, w.Url) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.Add(SignedWebhookSms.Header, SignedWebhookSms.Sign(w.Secret, body));
        return request;
    }

    internal static HttpRequestMessage Template(SmsSettingsOptions s, string to, string text)
    {
        var h = s.Http;
        if (string.IsNullOrWhiteSpace(h.Url)) throw new InvalidOperationException("Nexid:Otp:Sms:Http:Url is required.");
        var sender = s.SenderId ?? string.Empty;
        var url = h.Url.Replace("{to}", Uri.EscapeDataString(to), StringComparison.Ordinal)
            .Replace("{text}", Uri.EscapeDataString(text), StringComparison.Ordinal)
            .Replace("{sender}", Uri.EscapeDataString(sender), StringComparison.Ordinal);
        var get = string.Equals(h.Method, "GET", StringComparison.OrdinalIgnoreCase);
        var request = new HttpRequestMessage(get ? HttpMethod.Get : HttpMethod.Post, url);
        if (!get && !string.IsNullOrEmpty(h.Body))
        {
            var form = h.ContentType.Contains("x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase);
            string Enc(string v) => form ? Uri.EscapeDataString(v) : JsonEncodedText.Encode(v).ToString();
            var body = h.Body.Replace("{to}", Enc(to), StringComparison.Ordinal).Replace("{text}", Enc(text), StringComparison.Ordinal)
                .Replace("{sender}", Enc(sender), StringComparison.Ordinal);
            request.Content = new StringContent(body, Encoding.UTF8, h.ContentType);
        }
        foreach (var (name, value) in h.Headers) request.Headers.TryAddWithoutValidation(name, value);
        return request;
    }

    private async Task SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using (request)
        {
            using var response = await http.CreateClient(HttpClientName).SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return;
            var detail = await response.Content.ReadAsStringAsync(ct);
            logger.LogError("SMS provider {Provider} answered {Status}: {Detail}", Settings.Provider, (int)response.StatusCode, detail.Length > 500 ? detail[..500] : detail);
            throw new RemoteServiceExceptionDomain("sms", 502, "sms_failed", "The text message could not be sent. Try again in a moment.");
        }
    }
}
