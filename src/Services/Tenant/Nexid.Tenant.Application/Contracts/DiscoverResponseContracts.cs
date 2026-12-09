namespace Nexid.Tenant.Application.Contracts;

/// <param name="StartPath">Start the sign-in here (add <c>tenant</c>, <c>returnUrl</c> and <c>login_hint</c>), or null: sign in at Nexid.</param>
public sealed record DiscoverResponseContracts(string? StartPath, string? ProviderName, bool ForceSso);
