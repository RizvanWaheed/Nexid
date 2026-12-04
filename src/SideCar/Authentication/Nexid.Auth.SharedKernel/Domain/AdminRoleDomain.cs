using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>Administrative role inside a tenant (portal access).</summary>
[WireName("AdminRole")]
public enum AdminRoleDomain { None = 0, Auditor = 1, TenantAdmin = 2 }
