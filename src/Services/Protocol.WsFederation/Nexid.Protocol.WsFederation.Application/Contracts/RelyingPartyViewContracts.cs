namespace Nexid.Protocol.WsFederation.Application.Contracts;

public sealed record RelyingPartyViewContracts(Guid Id, Guid ApplicationId, RelyingPartyInputContracts Settings, string Issuer, string PassiveEndpoint, string MetadataUrl,
    IReadOnlyList<string> SigningCertificateThumbprints);
