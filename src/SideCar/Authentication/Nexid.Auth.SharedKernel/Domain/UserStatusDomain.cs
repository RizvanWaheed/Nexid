using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("UserStatus")]
public enum UserStatusDomain { Active = 0, Suspended = 1, Deprovisioned = 2, PendingVerification = 3 }
