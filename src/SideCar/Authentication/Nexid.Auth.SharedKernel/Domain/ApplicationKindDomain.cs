using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("ApplicationKind")]
public enum ApplicationKindDomain { Web = 0, SinglePage = 1, Native = 2, Machine = 3 }
