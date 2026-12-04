using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("IdentitySource")]
public enum IdentitySourceDomain { Local = 0, Ldap = 1, External = 2, Scim = 3 }
