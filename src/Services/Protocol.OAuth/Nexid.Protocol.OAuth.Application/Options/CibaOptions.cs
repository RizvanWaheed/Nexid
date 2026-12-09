namespace Nexid.Protocol.OAuth.Application.Options;

/// <summary>
/// <c>Nexid:OAuth:Ciba</c>: OpenID Connect Client-Initiated Backchannel Authentication for the whole installation.
/// Each organisation turns it on and chooses how its users are asked in Admin › Agent approvals.
/// </summary>
public sealed class CibaOptions
{
    public const string Section = "Nexid:OAuth:Ciba";

    /// <summary>Off: no backchannel authentication endpoint, whatever the organisations chose (and none advertised).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Longest lifetime of a request, whatever the client or the organisation asks.</summary>
    public TimeSpan MaxExpiry { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Seconds a polling client waits between token requests (grows by 5 on <c>slow_down</c>).</summary>
    public int Interval { get; set; } = 5;

    /// <summary>Pending requests one user can have at a time; more are refused (protects users from prompt floods).</summary>
    public int MaxPendingPerUser { get; set; } = 3;

    /// <summary>Ping mode: time allowed to deliver a notification to the client.</summary>
    public TimeSpan NotificationTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Development only: allow http notification endpoints on loopback addresses.</summary>
    public bool AllowHttpLoopbackNotifications { get; set; }
}
