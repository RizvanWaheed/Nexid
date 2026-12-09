using System.Globalization;
using System.Text;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>OpenID Connect Client-Initiated Backchannel Authentication (CIBA Core 1.0): constants and request rules.</summary>
public static class CibaRules
{
    public const string GrantType = "urn:openid:params:grant-type:ciba";

    public const string ModePoll = "poll";
    public const string ModePing = "ping";

    public const string StatusPending = "pending";
    public const string StatusApproved = "approved";
    public const string StatusDenied = "denied";
    public const string StatusExpired = "expired";
    public const string StatusRedeemed = "redeemed";

    public const string ViaPush = "push";
    public const string ViaAccount = "account";

    public const int MaxBindingMessage = 64;
    public const int MinUserCode = 4;
    public const int MaxUserCode = 32;

    public static bool IsMode(string? mode) => mode is ModePoll or ModePing;

    /// <summary>
    /// A binding message is short plain text the user can compare at a glance: 1–64 characters, no control characters,
    /// no markup. Null is fine here (whether it is required is the organisation's choice).
    /// </summary>
    public static bool IsValidBindingMessage(string? message) =>
        message is null || (message.Trim().Length is > 0 and <= MaxBindingMessage
                            && !message.Any(c => char.IsControl(c) || c is '<' or '>')
                            && !message.EnumerateRunes().Any(r => Rune.GetUnicodeCategory(r) is UnicodeCategory.Format or UnicodeCategory.PrivateUse));

    /// <summary>A user code is 4–32 characters with no spaces at the ends.</summary>
    public static bool IsValidUserCode(string? code) => code is not null && code.Length is >= MinUserCode and <= MaxUserCode && code == code.Trim();

    /// <summary>Lifetime of a request: what the client asked for (<c>requested_expiry</c>), else the organisation's default, at most the installation's maximum.</summary>
    public static TimeSpan Expiry(int? requestedSeconds, int defaultSeconds, TimeSpan maximum)
    {
        var seconds = requestedSeconds is > 0 ? requestedSeconds.Value : defaultSeconds;
        return TimeSpan.FromSeconds(Math.Clamp(seconds, 30, Math.Max(30, (int)maximum.TotalSeconds)));
    }

    /// <summary>
    /// The answer to a token request for a pending request: <c>slow_down</c> when the client polls sooner than its
    /// interval (the interval then grows by 5 seconds, RFC 8628 §3.5), else <c>authorization_pending</c>.
    /// </summary>
    public static (string Error, int Interval) Pending(DateTimeOffset? lastPolled, int interval, DateTimeOffset now) =>
        lastPolled is { } last && now - last < TimeSpan.FromSeconds(interval) ? ("slow_down", Math.Min(interval + 5, 60)) : ("authorization_pending", interval);

    /// <summary>The notification endpoint of a ping-mode client: https (http only on loopback, for development), no fragment or user info.</summary>
    public static bool IsValidNotificationEndpoint(string? uri, bool allowHttpLoopback) =>
        Uri.TryCreate(uri, UriKind.Absolute, out var u) && string.IsNullOrEmpty(u.Fragment) && string.IsNullOrEmpty(u.UserInfo)
        && (u.Scheme == Uri.UriSchemeHttps || (allowHttpLoopback && u.Scheme == Uri.UriSchemeHttp && u.IsLoopback));
}
