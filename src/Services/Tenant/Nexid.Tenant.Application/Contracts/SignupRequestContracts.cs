namespace Nexid.Tenant.Application.Contracts;

public sealed record SignupRequestContracts(string OrganisationName, string Slug, string Email, string Password, string? DisplayName, bool AcceptTerms);
