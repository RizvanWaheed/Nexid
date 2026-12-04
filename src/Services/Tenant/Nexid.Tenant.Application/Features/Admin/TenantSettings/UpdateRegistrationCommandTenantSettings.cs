using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>PUT <c>/api/admin/tenant/registration</c>: Update self-registration settings.</summary>
public sealed record UpdateRegistrationCommandTenantSettings(RegistrationPolicyDomain Input) : ICommandCqrs<OutcomeCqrs>;
