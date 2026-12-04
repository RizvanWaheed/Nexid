using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Contracts;

public sealed record ChildTenantViewContracts(Guid Id, string Slug, string Name, TenantStatusDomain Status, DateTimeOffset CreatedAt, int ActiveUsers, int Grandchildren);
