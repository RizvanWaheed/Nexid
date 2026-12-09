namespace Nexid.Auth.Otp.Application.Options;

/// <summary>
/// Any HTTP SMS API (<c>Nexid:Otp:Sms:Http</c>). <c>{to}</c>, <c>{text}</c> and <c>{sender}</c> in <see cref="Url"/> and
/// <see cref="Body"/> are replaced (URL-encoded in the URL, JSON- or form-encoded in the body per <see cref="ContentType"/>).
/// </summary>
public sealed class SmsHttpSettingsOptions
{
    public string? Url { get; set; }
    /// <summary><c>GET</c> or <c>POST</c>.</summary>
    public string Method { get; set; } = "POST";
    public string? Body { get; set; }
    public string ContentType { get; set; } = "application/json";
    /// <summary>Extra headers, e.g. <c>Authorization</c>.</summary>
    public Dictionary<string, string> Headers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
