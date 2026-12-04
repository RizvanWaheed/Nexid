namespace Nexid.Auth.Federation.Application.Services;

/// <summary>Normalised identity returned by an external provider.</summary>
public sealed record ExternalProfileServices(string Subject, string? Email, bool EmailVerified, string? Name, string? GivenName, string? FamilyName);
