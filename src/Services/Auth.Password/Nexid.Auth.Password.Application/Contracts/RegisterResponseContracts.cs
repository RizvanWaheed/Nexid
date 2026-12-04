namespace Nexid.Auth.Password.Application.Contracts;

/// <summary>"ok" with an assertion to establish a session, or "confirmation_required".</summary>
public sealed record RegisterResponseContracts(string Status, string? Assertion);
