using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>The protocol through which an application consumes Nexid identities; each one is served by its own microservice.</summary>
[WireName("AppProtocol")]
public enum AppProtocolDomain
{
    Oidc = 0,
    OAuth = 1,
    Saml = 2,
    WsFederation = 3,
    Radius = 4,
    Ldap = 5,
}
