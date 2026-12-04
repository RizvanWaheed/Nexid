namespace Nexid.Protocol.WsFederation.Application.Contracts;

/// <summary>RPs to clean up (wsignoutcleanup1.0 images) and where to go afterwards.</summary>
public sealed record WsFedSignOutPlanContracts(IReadOnlyList<string> CleanupUrls, string RedirectUrl);
