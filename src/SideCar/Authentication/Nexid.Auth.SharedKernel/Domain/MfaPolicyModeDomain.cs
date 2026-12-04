using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("MfaPolicyMode")]
public enum MfaPolicyModeDomain { Optional = 0, Required = 1, RequiredForGroups = 2 }
