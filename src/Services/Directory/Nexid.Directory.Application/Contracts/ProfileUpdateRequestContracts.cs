namespace Nexid.Directory.Application.Contracts;

public sealed record ProfileUpdateRequestContracts(string? DisplayName, string? GivenName, string? FamilyName, string? Locale, string? PhoneNumber);
