namespace Nexid.Bio.Abstractions;

/// <summary>A probe prepared once per request and scored against many candidates.</summary>
public interface IBiometricProbeAbstractions
{
    /// <summary>Similarity score; higher means more similar. Scale is engine-specific.</summary>
    double Score(IPreparedTemplateAbstractions candidate);
}
