using Nexid.Directory.Application.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin;

/// <summary>Application roles and their assignments (the entitlement side of OIDC apps registered in the Identity service).</summary>
public static class AdminAppRoleSupportAdmin
{
    public static void Validate(AppRoleInputContracts input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 128) throw new DomainValidationExceptionDomain("Role name is required (max 128).");
        if (input.MaxDurationDays is <= 0 or > 3650) throw new DomainValidationExceptionDomain("Max duration must be 1 – 3650 days.");
    }
}
