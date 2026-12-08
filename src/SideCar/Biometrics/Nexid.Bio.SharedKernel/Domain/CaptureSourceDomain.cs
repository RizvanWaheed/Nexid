using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>Where a capture came from; policies can restrict sources per purpose.</summary>
[WireName("CaptureSource")]
public enum CaptureSourceDomain
{
    Camera = 1,
    Scanner = 2,
    Upload = 3,
    Video = 4,
}
