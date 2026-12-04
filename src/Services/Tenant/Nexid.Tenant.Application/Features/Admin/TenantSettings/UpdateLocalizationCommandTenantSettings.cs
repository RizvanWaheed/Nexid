using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>PUT <c>/api/admin/tenant/localization</c>: Update the languages offered and the default language.</summary>
public sealed record UpdateLocalizationCommandTenantSettings(LocalizationPolicyDomain Input) : ICommandCqrs<OutcomeCqrs>;
