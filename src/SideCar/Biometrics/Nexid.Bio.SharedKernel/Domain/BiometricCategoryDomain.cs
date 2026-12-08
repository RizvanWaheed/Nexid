using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>Physiological (what you are) or behavioural (how you act).</summary>
[WireName("BiometricCategory")]
public enum BiometricCategoryDomain
{
    Physiological = 1,
    Behavioral = 2,
}
