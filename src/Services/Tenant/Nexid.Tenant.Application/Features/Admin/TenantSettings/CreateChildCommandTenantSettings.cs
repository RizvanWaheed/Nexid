using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>POST <c>/api/admin/tenant/children</c>: Create a child tenant.</summary>
public sealed record CreateChildCommandTenantSettings(ChildTenantInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
