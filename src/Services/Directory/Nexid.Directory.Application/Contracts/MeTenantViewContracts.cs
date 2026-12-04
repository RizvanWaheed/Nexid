using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

public sealed record MeTenantViewContracts(Guid Id, string Slug, string Name, SubscriptionPlanDomain Plan, TenantBrandingDomain Branding, IReadOnlyList<TenantChildDtoContracts> Children,
    LocalizationPolicyDomain Localization);
