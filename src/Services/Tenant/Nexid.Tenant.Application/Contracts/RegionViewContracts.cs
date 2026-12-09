namespace Nexid.Tenant.Application.Contracts;

public sealed record RegionViewContracts(string Code, string Name, string? PublicOrigin, bool Current);
