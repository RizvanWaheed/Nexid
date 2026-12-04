using Nexid.Auth.Tenancy;

namespace Nexid.Gateway.Context;

/// <param name="Tenant">Effective tenant of the request (null when none could be resolved).</param>
/// <param name="ActingOnChild">True when a tenant administrator administers a descendant tenant.</param>
/// <param name="SessionApplies">True when the browser session belongs to the effective tenant (or acts on its descendant).</param>
public sealed record TenantResolutionContext(TenantInfoTenancy? Tenant, bool ActingOnChild, bool SessionApplies);
