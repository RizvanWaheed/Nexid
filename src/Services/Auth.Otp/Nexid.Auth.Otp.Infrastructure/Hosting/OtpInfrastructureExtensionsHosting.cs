using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.Options;
using Nexid.Auth.Otp.Application.Services;
using Nexid.Auth.Otp.Infrastructure.Push;
using Nexid.Auth.Otp.Infrastructure.Sms;
using Nexid.Auth.Otp.Infrastructure.Workers;

namespace Nexid.Auth.Otp.Infrastructure.Hosting;

public static class OtpInfrastructureExtensionsHosting
{
    /// <summary>
    /// Options (<c>Nexid:Otp</c>), the SMS and push providers, the use-case services and housekeeping. The chosen providers'
    /// settings are checked at start-up; the <c>Log</c> SMS provider (codes in the log) is refused in Production.
    /// </summary>
    public static IServiceCollection AddOtpServices(this IServiceCollection services, IConfiguration configuration, bool production = false)
    {
        services.AddOptions<OtpSettingsOptions>().Bind(configuration.GetSection(OtpSettingsOptions.Section))
            .Validate(o => o.CodeLength is >= 6 and <= 10, "Nexid:Otp:CodeLength must be 6–10.")
            .Validate(o => o.CodeLifetime > TimeSpan.Zero && o.CodeLifetime <= TimeSpan.FromMinutes(30), "Nexid:Otp:CodeLifetime must be up to 30 minutes.")
            .Validate(o => o.MagicLinkLifetime > TimeSpan.Zero && o.MagicLinkLifetime <= TimeSpan.FromHours(1), "Nexid:Otp:MagicLinkLifetime must be up to an hour.")
            .Validate(o => o.MaxAttempts is >= 1 and <= 10, "Nexid:Otp:MaxAttempts must be 1–10.")
            .Validate(o => o.Sms.Provider.Trim().ToLowerInvariant() is "none" or "log" or "twilio" or "webhook" or "http",
                "Nexid:Otp:Sms:Provider must be None, Log, Twilio, Webhook or Http.")
            .Validate(o => o.Push.Provider.Trim().ToLowerInvariant() is "none" or "polling" or "webhook" or "fcm" or "apns",
                "Nexid:Otp:Push:Provider must be None, Polling, Webhook, Fcm or Apns.")
            .Validate(o => !(production && Is(o.Sms.Provider, "log")), "Nexid:Otp:Sms:Provider Log writes codes to the log and is refused in Production.")
            .Validate(o => !Is(o.Sms.Provider, "twilio") || Set(o.Sms.Twilio.AccountSid, o.Sms.Twilio.AuthToken) && (Set(o.Sms.Twilio.From) || Set(o.Sms.Twilio.MessagingServiceSid)),
                "Nexid:Otp:Sms:Twilio needs AccountSid, AuthToken and From or MessagingServiceSid.")
            .Validate(o => !Is(o.Sms.Provider, "webhook") || HttpsUrl(o.Sms.Webhook.Url, production) && Set(o.Sms.Webhook.Secret),
                "Nexid:Otp:Sms:Webhook needs an https Url and a Secret.")
            .Validate(o => !Is(o.Sms.Provider, "http") || HttpsUrl(o.Sms.Http.Url, production), "Nexid:Otp:Sms:Http needs an https Url.")
            .Validate(o => !Is(o.Push.Provider, "webhook") || HttpsUrl(o.Push.Webhook.Url, production) && Set(o.Push.Webhook.Secret),
                "Nexid:Otp:Push:Webhook needs an https Url and a Secret.")
            .Validate(o => !Is(o.Push.Provider, "fcm") || Set(o.Push.Fcm.ProjectId, o.Push.Fcm.ServiceAccount), "Nexid:Otp:Push:Fcm needs ProjectId and ServiceAccount.")
            .Validate(o => !Is(o.Push.Provider, "apns") || Set(o.Push.Apns.TeamId, o.Push.Apns.KeyId, o.Push.Apns.PrivateKey, o.Push.Apns.BundleId),
                "Nexid:Otp:Push:Apns needs TeamId, KeyId, PrivateKey and BundleId.")
            .ValidateOnStart();
        services.AddHttpClient(ConfiguredSmsSenderSms.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(15));
        services.AddHttpClient(ConfiguredPushNotifierPush.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddSingleton<ISmsSenderAbstractions, ConfiguredSmsSenderSms>();
        services.AddSingleton<IPushNotifierAbstractions, ConfiguredPushNotifierPush>();
        services.AddScoped<OtpChallengeService>();
        services.AddScoped<OtpDeliveryService>();
        services.AddScoped<OtpFactorService>();
        services.AddScoped<PushService>();
        services.AddScoped<ApprovalService>();
        services.AddHostedService<OtpHousekeepingWorker>();
        return services;
    }

    private static bool Is(string? provider, string name) => string.Equals(provider?.Trim(), name, StringComparison.OrdinalIgnoreCase);

    private static bool Set(params string?[] values) => values.All(v => !string.IsNullOrWhiteSpace(v));

    /// <summary>An absolute https URL (http is accepted outside Production, for a local gateway).</summary>
    private static bool HttpsUrl(string? url, bool production) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || !production && u.Scheme == Uri.UriSchemeHttp);
}
