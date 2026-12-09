namespace Nexid.Auth.Otp.Application.Options;

/// <summary>
/// Signed webhook (<c>Nexid:Otp:Sms:Webhook</c>): POST <c>{"to","text","tenant"}</c> to <see cref="Url"/> with header
/// <c>X-Nexid-Signature: sha256=&lt;hex HMAC of the body&gt;</c> keyed with <see cref="Secret"/>.
/// </summary>
public sealed class SmsWebhookSettingsOptions
{
    public string? Url { get; set; }
    public string? Secret { get; set; }
}
