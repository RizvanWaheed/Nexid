namespace Nexid.Protocol.WsFederation.Application.Contracts;

/// <summary>wsignin1.0 parameters: wtrealm, wreply, wctx, wfresh (minutes), wauth.</summary>
public sealed record WsFedSignInRequestContracts(string? Realm, string? Reply, string? Context, int? FreshMinutes, string? AuthMethod);
