using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Contracts;

[WireName("RewrapResult")]
public sealed record RewrapResultContracts(string ActiveKeyId, int Rewrapped, int Failed, int Remaining);
