using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record IdentityProviderInputContracts(
    string DisplayName,
    string EntityId,
    string SingleSignOnUrl,
    SamlBindingType SingleSignOnBinding,
    List<string> SigningCertificates,
    bool SignAuthnRequests,
    bool RequireSignedAssertions,
    NameIdFormat RequestedNameIdFormat,
    SamlAttributeMap? AttributeMap,
    bool AutoProvision,
    bool AutoLinkByEmail,
    Guid? DefaultGroupId,
    bool ShowOnLoginPage,
    bool Enabled,
    int ClockSkewSeconds);
