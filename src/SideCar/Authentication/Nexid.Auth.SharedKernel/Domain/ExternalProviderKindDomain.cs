using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("ExternalProviderKind")]
public enum ExternalProviderKindDomain { Google = 0, GitHub = 1, Microsoft = 2, Apple = 3, Oidc = 4 }
