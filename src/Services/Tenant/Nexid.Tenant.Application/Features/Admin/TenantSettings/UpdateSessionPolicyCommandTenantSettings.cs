using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>PUT <c>/api/admin/tenant/session-policy</c>: Update session policy.</summary>
public sealed record UpdateSessionPolicyCommandTenantSettings(SessionPolicyDomain Input) : ICommandCqrs<OutcomeCqrs>;
