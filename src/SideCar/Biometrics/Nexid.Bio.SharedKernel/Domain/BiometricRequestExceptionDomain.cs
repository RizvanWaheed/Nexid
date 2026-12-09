using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>The request breaks a capture rule (positions, frame counts, sources, file types) (400).</summary>
[WireName("BiometricRequestException")]
public sealed class BiometricRequestExceptionDomain(string code, string message) : NexidExceptionDomain(message, 400, code);
