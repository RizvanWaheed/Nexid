using Nexid.Protocol.WsFederation.Domain;

namespace Nexid.Protocol.WsFederation.Application.Contracts;

public sealed record WsFedTokenModelContracts(string Issuer, string Realm, WsFedTokenType TokenType, string NameId, string? NameIdFormat, DateTimeOffset AuthnInstant,
    string AuthnMethod, IReadOnlyList<WsFedClaimContracts> Claims, TimeSpan Lifetime);
