namespace Nexid.Auth.Contracts;

/// <summary>Signed proof of a verified factor; the browser hands it to POST /api/session/establish.</summary>
public sealed record AssertionResponseContracts(string Assertion);
