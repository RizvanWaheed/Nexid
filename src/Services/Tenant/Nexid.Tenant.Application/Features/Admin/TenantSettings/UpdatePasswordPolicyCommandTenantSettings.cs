using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>PUT <c>/api/admin/tenant/password-policy</c>: Update password policy.</summary>
public sealed record UpdatePasswordPolicyCommandTenantSettings(PasswordPolicyDomain Input) : ICommandCqrs<OutcomeCqrs>;
