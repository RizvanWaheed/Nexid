namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>
/// Asks the OTP service to reach the user about an approval request: push to their phones, and/or an e-mail or SMS
/// linking to My Account › Agent approvals.
/// </summary>
public sealed record CibaNotifyRequestContracts(Guid UserId, Guid RequestId, string ClientName, string? BindingMessage, IReadOnlyList<string> Scopes,
    DateTimeOffset ExpiresAt, bool Push, bool Email, bool Sms, string Link);
