namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>Successful upstream sign-in (first-factor assertion for the Session service) or an error code for the login page.</summary>
public sealed record FederationOutcomeContracts(string? Assertion, string? Error);
