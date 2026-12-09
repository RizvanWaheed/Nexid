namespace Nexid.Auth.Otp.Application.Contracts;

/// <summary>
/// From the OAuth service: reach the user about a client's backchannel authentication request (CIBA) — push to their
/// phones, and/or an e-mail or SMS with a link to My Account › Agent approvals.
/// </summary>
public sealed record ApprovalNotifyRequestContracts(Guid UserId, Guid RequestId, string ClientName, string? BindingMessage, IReadOnlyList<string> Scopes,
    DateTimeOffset ExpiresAt, bool Push, bool Email, bool Sms, string Link);
