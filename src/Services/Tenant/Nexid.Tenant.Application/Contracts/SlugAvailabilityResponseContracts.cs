namespace Nexid.Tenant.Application.Contracts;

public sealed record SlugAvailabilityResponseContracts(string Slug, bool Available, string? Error);
