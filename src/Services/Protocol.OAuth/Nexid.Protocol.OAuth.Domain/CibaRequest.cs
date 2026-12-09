using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>
/// A backchannel authentication request (OpenID Connect CIBA): a client — typically an AI agent — asks Nexid to get a
/// user's approval out of band. It is pending until the user approves or denies it (on a phone, from an e-mail or SMS
/// link, or in My Account), or until it expires; an approved request is redeemed once at the token endpoint.
/// </summary>
public sealed class CibaRequest : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }

    /// <summary>SHA-256 of the <c>auth_req_id</c> handed to the client (the value itself is never stored).</summary>
    public required string AuthReqIdHash { get; set; }

    public required string ClientId { get; set; }
    public Guid ApplicationId { get; set; }

    /// <summary>The user the hint resolved to; null when it matched nobody (the request then simply never gets approved).</summary>
    public Guid? UserId { get; set; }

    public List<string> Scopes { get; set; } = [];

    /// <summary>The API resource (RFC 8707) the tokens are for, if one was named.</summary>
    public string? Resource { get; set; }

    public string? BindingMessage { get; set; }
    public string? AcrValues { get; set; }

    /// <summary><see cref="CibaRules.ModePoll"/> or <see cref="CibaRules.ModePing"/>.</summary>
    public string DeliveryMode { get; set; } = CibaRules.ModePoll;

    /// <summary>Ping mode: the bearer token the client gave for its notification endpoint (protected at rest).</summary>
    public string? NotificationTokenProtected { get; set; }

    /// <summary>Ping mode: the <c>auth_req_id</c>, protected at rest, to post back to the client once the user has answered.</summary>
    public string? AuthReqIdProtected { get; set; }

    public string Status { get; set; } = CibaRules.StatusPending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Seconds a polling client waits between token requests (raised on <c>slow_down</c>).</summary>
    public int Interval { get; set; } = 5;

    public DateTimeOffset? LastPolledAt { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }

    /// <summary>How the user answered: push, account (My Account, reached directly or from an e-mail or SMS link).</summary>
    public string? DecidedVia { get; set; }

    /// <summary>Authentication methods of the approval (RFC 8176), carried into the tokens.</summary>
    public List<string> Amr { get; set; } = [];

    /// <summary>When the client was notified (ping mode).</summary>
    public DateTimeOffset? NotifiedAt { get; set; }

    /// <summary>When the tokens were issued: an approval is redeemed once.</summary>
    public DateTimeOffset? RedeemedAt { get; set; }
}
