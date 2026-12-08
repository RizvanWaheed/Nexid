namespace Nexid.Bio.Contracts;

public sealed record LivenessResultContracts(double Score, bool IsLive, string Method, string? Reason);
