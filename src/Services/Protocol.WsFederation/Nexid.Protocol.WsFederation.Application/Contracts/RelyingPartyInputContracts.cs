using Nexid.Protocol.WsFederation.Domain;

namespace Nexid.Protocol.WsFederation.Application.Contracts;

public sealed record RelyingPartyInputContracts(string Realm, List<string> ReplyUrls, WsFedTokenType TokenType, string NameIdClaim, int TokenLifetimeMinutes);
