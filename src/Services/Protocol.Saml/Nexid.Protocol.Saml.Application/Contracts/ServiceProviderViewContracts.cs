using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record ServiceProviderViewContracts(Guid Id, Guid ApplicationId, ServiceProviderInputContracts Settings, IReadOnlyList<CertificateViewContracts> Certificates,
    IdpEndpointsViewContracts IdentityProvider);
