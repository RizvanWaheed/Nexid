using Nexid.Bio.Images;

namespace Nexid.Bio.Contracts;

/// <summary>A decoded frame that passed quality gating, with its 0–100 quality score.</summary>
public sealed record QualifiedFrameContracts(RgbImage Image, double Quality);
