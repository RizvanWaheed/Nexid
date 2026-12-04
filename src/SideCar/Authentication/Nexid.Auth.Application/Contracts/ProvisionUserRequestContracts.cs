namespace Nexid.Auth.Contracts;

/// <summary>Full user state as asserted by the provisioning client (create or replace).</summary>
public sealed record ProvisionUserRequestContracts(string UserName, string? Email, string? DisplayName, string? GivenName, string? FamilyName, string? Department,
    string? JobTitle, string? PhoneNumber, string? Locale, string? ExternalId, bool Active, Guid? ConnectorId);
