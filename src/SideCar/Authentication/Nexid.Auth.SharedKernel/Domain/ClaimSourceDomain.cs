using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("ClaimSource")]
public enum ClaimSourceDomain { UserAttribute = 0, Static = 1, GroupNames = 2, AppRoles = 3 }
