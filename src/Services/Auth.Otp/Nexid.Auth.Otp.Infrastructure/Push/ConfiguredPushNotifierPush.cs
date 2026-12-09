using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.Options;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.Otp.Infrastructure.Sms;

namespace Nexid.Auth.Otp.Infrastructure.Push;

/// <summary>
/// Wakes registered phones up (<c>Nexid:Otp:Push:Provider</c>): <c>Polling</c> sends nothing (the app polls),
/// <c>Webhook</c> posts a signed JSON message to your notification service, <c>Fcm</c> uses Firebase Cloud Messaging
/// HTTP v1 (OAuth 2.0 with the service account), <c>Apns</c> uses Apple's token-based HTTP/2 API. The notification only
/// carries the request id: the phone fetches the details with a signed request. Failures are logged, never thrown.
/// </summary>
public sealed class ConfiguredPushNotifierPush(IHttpClientFactory http, IOptions<OtpSettingsOptions> options, TimeProvider time, ILogger<ConfiguredPushNotifierPush> logger)
    : IPushNotifierAbstractions
{
    public const string HttpClientName = "otp-push";
    private const string Title = "Sign-in request";
    private const string Body = "Open to approve or deny.";

    private static readonly SemaphoreSlim TokenLock = new(1, 1);
    private static (string Token, DateTimeOffset Expires)? _fcmToken;
    private static (string Token, DateTimeOffset Expires)? _apnsToken;

    private PushSettingsOptions Settings => options.Value.Push;

    public bool Enabled => Settings.Enabled;

    public async Task NotifyAsync(PushDevice device, string? pushToken, Guid challengeId, string tenantSlug, CancellationToken ct)
    {
        try
        {
            switch (Settings.Provider.Trim().ToLowerInvariant())
            {
                case "webhook":
                    await WebhookAsync(device, pushToken, challengeId, tenantSlug, ct);
                    break;
                case "fcm" when !string.IsNullOrEmpty(pushToken):
                    await FcmAsync(pushToken, challengeId, tenantSlug, ct);
                    break;
                case "apns" when !string.IsNullOrEmpty(pushToken):
                    await ApnsAsync(pushToken, challengeId, tenantSlug, ct);
                    break;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or CryptographicException or JsonException)
        {
            logger.LogWarning(ex, "Push notification to device {DeviceId} failed; the app can still poll", device.Id);
        }
    }

    private async Task WebhookAsync(PushDevice device, string? pushToken, Guid challengeId, string tenantSlug, CancellationToken ct)
    {
        var w = Settings.Webhook;
        if (string.IsNullOrWhiteSpace(w.Url) || string.IsNullOrWhiteSpace(w.Secret))
            throw new InvalidOperationException("Nexid:Otp:Push:Webhook:Url and Secret are required.");
        var body = JsonSerializer.Serialize(new { deviceId = device.Id, platform = device.Platform, pushToken, challengeId, tenant = tenantSlug });
        using var request = new HttpRequestMessage(HttpMethod.Post, w.Url) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.Add(SignedWebhookSms.Header, SignedWebhookSms.Sign(w.Secret, body));
        await EnsureAsync(await http.CreateClient(HttpClientName).SendAsync(request, ct), "webhook", ct);
    }

    // ------------------------------------------------------------ Firebase Cloud Messaging HTTP v1
    private async Task FcmAsync(string token, Guid challengeId, string tenantSlug, CancellationToken ct)
    {
        var f = Settings.Fcm;
        if (string.IsNullOrWhiteSpace(f.ProjectId) || string.IsNullOrWhiteSpace(f.ServiceAccount))
            throw new InvalidOperationException("Nexid:Otp:Push:Fcm:ProjectId and ServiceAccount are required.");
        var access = await FcmAccessTokenAsync(f, ct);
        var message = new
        {
            message = new
            {
                token,
                notification = new { title = Title, body = Body },
                data = new Dictionary<string, string> { ["challengeId"] = challengeId.ToString(), ["tenant"] = tenantSlug, ["type"] = "nexid.push" },
                android = new { priority = "high" },
            },
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://fcm.googleapis.com/v1/projects/{Uri.EscapeDataString(f.ProjectId)}/messages:send")
        {
            Content = JsonContent.Create(message),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        await EnsureAsync(await http.CreateClient(HttpClientName).SendAsync(request, ct), "fcm", ct);
    }

    private async Task<string> FcmAccessTokenAsync(FcmSettingsOptions f, CancellationToken ct)
    {
        await TokenLock.WaitAsync(ct);
        try
        {
            if (_fcmToken is { } cached && cached.Expires > time.GetUtcNow().AddMinutes(5)) return cached.Token;
            using var account = JsonDocument.Parse(ReadSecret(f.ServiceAccount!));
            var email = account.RootElement.GetProperty("client_email").GetString()!;
            var pem = account.RootElement.GetProperty("private_key").GetString()!;
            var tokenUri = account.RootElement.TryGetProperty("token_uri", out var u) ? u.GetString()! : "https://oauth2.googleapis.com/token";
            var now = time.GetUtcNow().ToUnixTimeSeconds();
            using var rsa = RSA.Create();
            rsa.ImportFromPem(pem);
            var assertion = Jwt(new { alg = "RS256", typ = "JWT" },
                new { iss = email, scope = "https://www.googleapis.com/auth/firebase.messaging", aud = tokenUri, iat = now, exp = now + 3600 },
                data => rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
            using var response = await http.CreateClient(HttpClientName).PostAsync(tokenUri, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer", ["assertion"] = assertion,
            }), ct);
            await EnsureAsync(response, "fcm-oauth", ct, dispose: false);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var token = json.RootElement.GetProperty("access_token").GetString()!;
            var expires = time.GetUtcNow().AddSeconds(json.RootElement.TryGetProperty("expires_in", out var e) ? e.GetInt32() : 3600);
            _fcmToken = (token, expires);
            return token;
        }
        finally
        {
            TokenLock.Release();
        }
    }

    // ------------------------------------------------------------ Apple Push Notification service
    private async Task ApnsAsync(string token, Guid challengeId, string tenantSlug, CancellationToken ct)
    {
        var a = Settings.Apns;
        if (string.IsNullOrWhiteSpace(a.TeamId) || string.IsNullOrWhiteSpace(a.KeyId) || string.IsNullOrWhiteSpace(a.PrivateKey) || string.IsNullOrWhiteSpace(a.BundleId))
            throw new InvalidOperationException("Nexid:Otp:Push:Apns:TeamId, KeyId, PrivateKey and BundleId are required.");
        var host = a.Production ? "api.push.apple.com" : "api.sandbox.push.apple.com";
        var payload = new
        {
            aps = new { alert = new { title = Title, body = Body }, sound = "default" },
            challengeId, tenant = tenantSlug, type = "nexid.push",
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://{host}/3/device/{Uri.EscapeDataString(token)}")
        {
            Version = HttpVersion.Version20, VersionPolicy = HttpVersionPolicy.RequestVersionExact, Content = JsonContent.Create(payload),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("bearer", ApnsToken(a));
        request.Headers.Add("apns-topic", a.BundleId);
        request.Headers.Add("apns-push-type", "alert");
        request.Headers.Add("apns-priority", "10");
        await EnsureAsync(await http.CreateClient(HttpClientName).SendAsync(request, ct), "apns", ct);
    }

    private string ApnsToken(ApnsSettingsOptions a)
    {
        // Apple accepts a provider token for up to an hour and rejects one refreshed more often than every 20 minutes.
        if (_apnsToken is { } cached && cached.Expires > time.GetUtcNow()) return cached.Token;
        using var key = ECDsa.Create();
        key.ImportFromPem(ReadSecret(a.PrivateKey!));
        var token = Jwt(new { alg = "ES256", kid = a.KeyId }, new { iss = a.TeamId, iat = time.GetUtcNow().ToUnixTimeSeconds() },
            data => key.SignData(data, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        _apnsToken = (token, time.GetUtcNow().AddMinutes(45));
        return token;
    }

    private static string Jwt(object header, object claims, Func<byte[], byte[]> sign)
    {
        var input = Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(header)) + "." + Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(claims));
        return input + "." + Base64Url.EncodeToString(sign(Encoding.ASCII.GetBytes(input)));
    }

    /// <summary>A value, or the contents of the file it names.</summary>
    private static string ReadSecret(string valueOrPath) =>
        !valueOrPath.TrimStart().StartsWith('{') && !valueOrPath.Contains("-----BEGIN", StringComparison.Ordinal) && File.Exists(valueOrPath)
            ? File.ReadAllText(valueOrPath)
            : valueOrPath;

    private async Task EnsureAsync(HttpResponseMessage response, string provider, CancellationToken ct, bool dispose = true)
    {
        try
        {
            if (response.IsSuccessStatusCode) return;
            var detail = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"{provider} answered {(int)response.StatusCode}: {(detail.Length > 300 ? detail[..300] : detail)}");
        }
        finally
        {
            if (dispose) response.Dispose();
        }
    }
}
