using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("DsarStatus")]
public enum DsarStatusDomain { Received = 0, InProgress = 1, Completed = 2, Rejected = 3 }
