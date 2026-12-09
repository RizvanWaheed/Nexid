using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>Which finger, eye, hand or ear a sample comes from; Unspecified for face and gait.</summary>
[WireName("BiometricPosition")]
public enum BiometricPositionDomain
{
    Unspecified = 0,
    RightThumb = 1,
    RightIndex = 2,
    RightMiddle = 3,
    RightRing = 4,
    RightLittle = 5,
    LeftThumb = 6,
    LeftIndex = 7,
    LeftMiddle = 8,
    LeftRing = 9,
    LeftLittle = 10,
    LeftEye = 20,
    RightEye = 21,
    LeftHand = 30,
    RightHand = 31,
    LeftEar = 40,
    RightEar = 41,
}
