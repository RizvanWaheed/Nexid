using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>PUT <c>/api/admin/tenant/residency</c>: Restrict transfers of personal data out of the region.</summary>
public sealed record UpdateResidencyCommandTenantSettings(ResidencyInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
