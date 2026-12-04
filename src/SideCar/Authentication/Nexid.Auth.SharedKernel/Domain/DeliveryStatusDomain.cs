using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("DeliveryStatus")]
public enum DeliveryStatusDomain { Pending = 0, Succeeded = 1, Failed = 2 }
