namespace Nexid.Auth.Totp.Application.Contracts;

/// <summary><see cref="PendingToken"/> is supplied during forced enrolment so the new factor also completes the sign-in.</summary>
public sealed record EnableTotpRequestContracts(string Code, string? PendingToken);
