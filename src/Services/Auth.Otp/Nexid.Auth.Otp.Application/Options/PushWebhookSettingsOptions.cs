namespace Nexid.Auth.Otp.Application.Options;

/// <summary>
/// Push webhook (<c>Nexid:Otp:Push:Webhook</c>): POST <c>{"deviceId","platform","pushToken","challengeId","tenant"}</c> with
/// header <c>X-Nexid-Signature: sha256=&lt;hex HMAC of the body&gt;</c>.
/// </summary>
public sealed class PushWebhookSettingsOptions
{
    public string? Url { get; set; }
    public string? Secret { get; set; }
}
