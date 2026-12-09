namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Channel"><c>email</c> or <c>sms</c>.</param>
public sealed record MfaSendRequestContracts(string PendingToken, string Channel, string? Locale);
