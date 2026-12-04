namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SamlResponseExpectationsContracts(string IdpEntityId, IReadOnlyList<string> IdpCertificates, string SpEntityId, string AcsUrl, string? InResponseTo,
    bool RequireSignedAssertion, TimeSpan ClockSkew, DateTimeOffset Now);
