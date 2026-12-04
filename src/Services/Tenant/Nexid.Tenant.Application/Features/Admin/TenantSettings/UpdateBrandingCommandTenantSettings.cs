using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>PUT <c>/api/admin/tenant/branding</c>: Update branding.</summary>
public sealed record UpdateBrandingCommandTenantSettings(TenantBrandingDomain Input) : ICommandCqrs<OutcomeCqrs>;
