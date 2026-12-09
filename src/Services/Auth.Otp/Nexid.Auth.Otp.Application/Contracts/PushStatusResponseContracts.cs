namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Status"><c>pending</c>, <c>approved</c> (with the assertion), <c>denied</c> or <c>expired</c>.</param>
public sealed record PushStatusResponseContracts(string Status, string? Assertion);
