namespace Nexid.Bio.Contracts;

/// <summary>Why a capture is processed; liveness and source policies differ per purpose.</summary>
public enum CapturePurposeContracts
{
    Enrollment = 1,
    Verification = 2,
    Identification = 3,
}
