using Nexid.Auth.Contracts;
using TenantEntity = Nexid.Tenant.Domain.Tenant;
using Nexid.Tenant.Domain;

namespace Nexid.Tenant.Application.Services;

public sealed record ProvisioningResultServices(TenantEntity Tenant, UserDtoContracts Admin, ReferenceAppDtoContracts ReferenceApp);
