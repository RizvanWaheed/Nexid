namespace Nexid.Gateway.Routing;

/// <summary>One public path pattern and the service that owns it. Lower order wins on overlapping patterns.</summary>
public sealed record RouteSpecRouting(string Path, string Service, int Order = 0, string? RateLimit = null);
