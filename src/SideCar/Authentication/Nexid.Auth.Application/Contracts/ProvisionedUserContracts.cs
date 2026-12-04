namespace Nexid.Auth.Contracts;

public sealed record ProvisionedUserContracts(Guid Id, string UserName, string? Email, string? DisplayName, string? GivenName, string? FamilyName, string? Department,
    string? JobTitle, string? PhoneNumber, string? Locale, string? ExternalId, bool Active, DateTimeOffset CreatedAt, DateTimeOffset LastModified,
    IReadOnlyList<ProvisionedRefContracts> Groups);
