using System.Security.Cryptography;
using System.Text;

namespace Nexid.Auth.Otp.Infrastructure.Sms;

/// <summary>HMAC-SHA256 signature header shared by the SMS and push webhooks.</summary>
public static class SignedWebhookSms
{
    public const string Header = "X-Nexid-Signature";

    public static string Sign(string secret, string body) =>
        "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)));
}
