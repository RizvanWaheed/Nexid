namespace Nexid.Tenant.Application.Contracts;

public sealed record ChildTenantInputContracts(string Name, string Slug, string AdminEmail, string? AdminDisplayName);
