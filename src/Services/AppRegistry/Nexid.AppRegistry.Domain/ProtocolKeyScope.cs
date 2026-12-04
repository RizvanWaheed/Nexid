using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Domain;

/// <summary>
/// OAuth/OIDC client ids are minted by Nexid and unique across all tenants, so a token or authorize request can be routed to its
/// tenant by client id alone. SAML entity ids, WS-Federation realms, RADIUS client names and LDAP DNs are chosen by the
/// third party (two tenants may both federate "https://saml.salesforce.com"), so they are unique per tenant and every
/// request for them carries the tenant in its URL or connection.
/// </summary>
public static class ProtocolKeyScope
{
    public static bool IsGlobal(AppProtocolDomain protocol) => protocol is AppProtocolDomain.Oidc or AppProtocolDomain.OAuth;
}
