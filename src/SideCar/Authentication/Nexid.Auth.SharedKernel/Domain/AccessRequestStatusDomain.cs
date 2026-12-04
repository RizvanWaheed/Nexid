using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("AccessRequestStatus")]
public enum AccessRequestStatusDomain { Pending = 0, Approved = 1, Rejected = 2, Cancelled = 3, Expired = 4 }
