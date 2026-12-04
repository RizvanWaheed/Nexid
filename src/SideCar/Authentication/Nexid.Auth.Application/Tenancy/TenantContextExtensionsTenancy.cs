using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Tenancy;

public static class TenantContextExtensionsTenancy
{
    public static TenantInfoTenancy Require(this ITenantContextTenancy context) =>
        context.Tenant ?? throw new DomainValidationExceptionDomain("Unknown or missing organisation (tenant).");
}
